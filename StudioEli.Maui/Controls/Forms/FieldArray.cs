// Depends on: Controls/Forms/FormField.cs (IFieldScope), Controls/Actions.cs (Button), Controls/Inputs/Symbol.cs, Controls/Inputs/KeyInput.cs
using System.Collections;
using System.Collections.Specialized;
using System.Windows.Input;

namespace StudioEli;

/// <summary>
/// FieldArray repeats a group of fields per item (shared/07): add, remove and reorder, with rows keyed by item so a
/// moved row keeps its field state. Fields inside a row submit as Name[index].Field, such as Items[0].Title.
/// </summary>
public class FieldArray : ThemedView
{
    public static readonly BindableProperty NameProperty = Prop<FieldArray, string>(nameof(Name), "");
    public static readonly BindableProperty ItemsSourceProperty = Prop<FieldArray, IList?>(nameof(ItemsSource), null, structure: true,
        changed: (a, o, n) => a.Observe(o, n));
    public static readonly BindableProperty ItemTemplateProperty = Prop<FieldArray, DataTemplate?>(nameof(ItemTemplate), null, structure: true);
    public static readonly BindableProperty AddTextProperty = Prop<FieldArray, string>(nameof(AddText), "Add");
    public static readonly BindableProperty CanReorderProperty = Prop<FieldArray, bool>(nameof(CanReorder), true);
    public static readonly BindableProperty MaxItemsProperty = Prop<FieldArray, int>(nameof(MaxItems), int.MaxValue);
    public static readonly BindableProperty MinItemsProperty = Prop<FieldArray, int>(nameof(MinItems), 0);

    /// <summary>The name prefix of the fields inside: Items gives Items[0].Title.</summary>
    public string Name { get => (string)GetValue(NameProperty); set => SetValue(NameProperty, value); }
    /// <summary>The items, usually an ObservableCollection. Each row's BindingContext is its item.</summary>
    public IList? ItemsSource { get => (IList?)GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    /// <summary>The fields of one row, usually FormFields bound to the item.</summary>
    public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    /// <summary>The verb on the add button.</summary>
    public string AddText { get => (string)GetValue(AddTextProperty); set => SetValue(AddTextProperty, value); }
    public bool CanReorder { get => (bool)GetValue(CanReorderProperty); set => SetValue(CanReorderProperty, value); }
    public int MaxItems { get => (int)GetValue(MaxItemsProperty); set => SetValue(MaxItemsProperty, value); }
    public int MinItems { get => (int)GetValue(MinItemsProperty); set => SetValue(MinItemsProperty, value); }

    /// <summary>Creates the item the add button appends. Without it the add button is hidden.</summary>
    public Func<object>? ItemFactory { get; set; }

    public ICommand AddCommand { get; }
    /// <summary>Parameter: the item.</summary>
    public ICommand RemoveCommand { get; }
    /// <summary>Parameter: the item.</summary>
    public ICommand MoveUpCommand { get; }
    /// <summary>Parameter: the item.</summary>
    public ICommand MoveDownCommand { get; }

    readonly VerticalStackLayout _rows = new();
    readonly Button _add = new() { Variant = ButtonVariant.Secondary, Size = ButtonSize.Sm };
    readonly Dictionary<object, Row> _byItem = new(ReferenceEqualityComparer.Instance);

    public FieldArray()
    {
        AddCommand = new Command(() =>
        {
            if (ItemFactory is { } make && ItemsSource is { } list && list.Count < MaxItems) list.Add(make());
        });
        RemoveCommand = new Command<object>(item =>
        {
            if (ItemsSource is { } list && list.Count > MinItems) list.Remove(item);
        });
        MoveUpCommand = new Command<object>(item => Move(item, -1));
        MoveDownCommand = new Command<object>(item => Move(item, 1));
        _add.Command = AddCommand;
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S12, Children = { _rows, _add } };
        Ready();
    }

    void Move(object item, int delta)
    {
        if (ItemsSource is not { } list) return;
        var from = list.IndexOf(item);
        var to = from + delta;
        if (from < 0 || to < 0 || to >= list.Count) return;
        list.RemoveAt(from);
        list.Insert(to, item);
    }

    void Observe(IList? oldList, IList? newList)
    {
        if (oldList is INotifyCollectionChanged o) o.CollectionChanged -= OnItemsChanged;
        if (newList is INotifyCollectionChanged n) n.CollectionChanged += OnItemsChanged;
    }

    void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Refresh(structure: true);

    protected override void Rebuild()
    {
        var items = ItemsSource?.Cast<object>().ToList() ?? [];
        foreach (var gone in _byItem.Keys.Where(k => !items.Contains(k, ReferenceEqualityComparer.Instance)).ToList())
            _byItem.Remove(gone);

        _rows.Clear();
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (!_byItem.TryGetValue(item, out var row))
            {
                var content = ItemTemplate?.CreateContent() as View ?? new ContentView();
                row = new Row(this, item, content);
                _byItem[item] = row;
            }
            row.Index = i;
            _rows.Add(row);
        }
    }

    protected override void Restyle()
    {
        var count = ItemsSource?.Count ?? 0;
        _add.Text = AddText;
        _add.IsVisible = ItemFactory is not null;
        _add.IsEnabled = IsEnabled && count < MaxItems;
        _rows.Spacing = Tokens.Space.S12;
        foreach (var row in _byItem.Values) row.Update(count);
    }

    /// <summary>One item: its fields, then move and remove buttons; a rule under it.</summary>
    sealed class Row : Grid, IFieldScope
    {
        readonly FieldArray _owner;
        readonly object _item;
        readonly Cell _up, _down, _remove;

        public int Index { get; set; }
        public string Prefix => $"{_owner.Name}[{Index}].";

        public Row(FieldArray owner, object item, View content)
        {
            _owner = owner;
            _item = item;
            content.BindingContext = item;
            ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)];
            RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)];
            ColumnSpacing = Tokens.Space.S12;
            RowSpacing = Tokens.Space.S12;
            _up = Tool(SymbolKind.ChevronUp, "Move up", owner.MoveUpCommand);
            _down = Tool(SymbolKind.ChevronDown, "Move down", owner.MoveDownCommand);
            _remove = Tool(SymbolKind.Close, "Remove", owner.RemoveCommand);
            this.Add(content, 0, 0);
            this.Add(new HorizontalStackLayout { Spacing = Tokens.Space.S4, VerticalOptions = LayoutOptions.Start, Children = { _up, _down, _remove } }, 1, 0);
            var rule = Box.HRule();
            this.Add(rule, 0, 1);
            SetColumnSpan((BindableObject)rule, 2);
        }

        Cell Tool(SymbolKind kind, string name, ICommand command)
        {
            var frame = new Panel { WidthRequest = 32, HeightRequest = 32, Content = new Symbol(kind, 12, Tokens.Key.InkMuted) };
            var ring = new FocusRing();
            var cell = new Cell(new Grid { Children = { frame, ring } }, c =>
            {
                frame.StrokeInk = !c.IsEnabled ? Tokens.Key.RuleFaint : c.Hovered ? Tokens.Key.Ink : Tokens.Key.Rule;
                ((Symbol)frame.Content).Ink = c.IsEnabled ? Tokens.Key.Ink : Tokens.Key.InkFaint;
            })
            { Command = command, CommandParameter = _item };
            if (Platform.IsTouch) cell.MinimumWidthRequest = cell.MinimumHeightRequest = Tokens.Sizes.Touch;
            KeyInput.AttachActivation(cell, ring);
            SemanticProperties.SetDescription(cell, name);
            return cell;
        }

        public void Update(int count)
        {
            _up.IsVisible = _down.IsVisible = _owner.CanReorder;
            _up.IsEnabled = Index > 0;
            _down.IsEnabled = Index < count - 1;
            _remove.IsEnabled = count > _owner.MinItems;
            _up.Refresh();
            _down.Refresh();
            _remove.Refresh();
        }
    }
}
