// Depends on: Controls/Overlays/Popover.cs, Controls/Overlays/OverlayHost.cs, Controls/Forms.cs (BareEntry), Controls/Inputs/Symbol.cs, Controls/Forms/IFormValueControl.cs
namespace StudioEli;

/// <summary>
/// Combobox is a text field with a filtered list of suggestions in a Popover (prefab §5). The matched part of
/// each row is in accent-text; an empty result shows NO MATCHES. Return picks the first match.
/// </summary>
public class Combobox : ThemedView, IFormValueControl
{
    public static readonly BindableProperty LabelProperty = Prop<Combobox, string>(nameof(Label), "");
    public static readonly BindableProperty ItemsProperty = Prop<Combobox, IList<string>?>(nameof(Items), null);
    public static readonly BindableProperty TextProperty = Prop<Combobox, string>(nameof(Text), "", BindingMode.TwoWay,
        changed: (c, _, n) => c.OnTextChanged(n));
    public static readonly BindableProperty SelectedItemProperty = Prop<Combobox, string?>(nameof(SelectedItem), null, BindingMode.TwoWay,
        changed: (c, _, n) => c.SelectionChanged?.Invoke(c, n));
    public static readonly BindableProperty PlaceholderProperty = Prop<Combobox, string>(nameof(Placeholder), "");
    public static readonly BindableProperty DensityProperty = Prop<Combobox, Density>(nameof(Density), Density.Comfortable);
    public static readonly BindableProperty IsInvalidProperty = Prop<Combobox, bool>(nameof(IsInvalid), false);

    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public IList<string>? Items { get => (IList<string>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    /// <summary>The typed text.</summary>
    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    /// <summary>The item picked from the list, or null while the text matches none.</summary>
    public string? SelectedItem { get => (string?)GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    public string Placeholder { get => (string)GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }
    public bool IsInvalid { get => (bool)GetValue(IsInvalidProperty); set => SetValue(IsInvalidProperty, value); }
    /// <summary>Whether an item matches the text. Default: contains, ignoring case.</summary>
    public Func<string, string, bool>? Filter { get; set; }

    public event EventHandler<string?>? SelectionChanged;
    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    readonly TextBlock _label = new(Tokens.Text.Label, Tokens.Key.InkMuted);
    readonly Panel _frame = new();
    readonly BareEntry _entry = new() { FontFamily = Fonts.MonoRegular, FontSize = Tokens.Text.Body.Size, VerticalOptions = LayoutOptions.Fill, VerticalTextAlignment = TextAlignment.Center };
    readonly Symbol _caret = new(SymbolKind.Caret, 10, Tokens.Key.InkMuted);
    readonly Popover _popover = new() { MatchAnchorWidth = true };
    readonly VerticalStackLayout _list = new();
    readonly ScrollView _scroll;
    readonly TextBlock _empty = new(Tokens.Text.Meta, Tokens.Key.InkMuted, "No matches") { Margin = new Thickness(Tokens.Space.S12, Tokens.Space.S10) };
    readonly List<(Cell Cell, TextBlock Label, string Item)> _rows = [];
    bool _picking;

    public Combobox()
    {
        var caretCell = new Cell(_caret) { WidthRequest = Tokens.Sizes.Touch };
        caretCell.Clicked += (_, _) =>
        {
            if (_popover.IsOpen) _popover.IsOpen = false;
            else Open();
        };
        SemanticProperties.SetDescription(caretCell, "Show suggestions");
        var row = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)] };
        row.Add(_entry, 0);
        row.Add(caretCell, 1);
        _frame.Content = row;

        _entry.TextChanged += (_, e) => Text = e.NewTextValue ?? "";
        _entry.Focused += (_, _) =>
        {
            Refresh();
            Open();
        };
        _entry.Unfocused += (_, _) =>
        {
            Refresh();
            FormBlurred?.Invoke(this, EventArgs.Empty);
        };
        _entry.Completed += (_, _) =>
        {
            if (_rows.Count > 0) Pick(_rows[0].Item);
            else _popover.IsOpen = false;
        };

        _scroll = new ScrollView { Content = _list };
        _popover.Content = _scroll;
        _popover.Anchor = _frame;
        _popover.Closed += (_, _) => Refresh();

        Content = new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { _label, _frame } };
        Ready();
    }

    object? IFormValueControl.FormValue { get => Text; set => Text = value as string ?? ""; }

    public bool FocusControl() => _entry.Focus();

    void OnTextChanged(string text)
    {
        if (_entry.Text != text) _entry.Text = text;
        if (_picking) return;
        if (SelectedItem is not null && SelectedItem != text) SelectedItem = null;
        FormValueChanged?.Invoke(this, EventArgs.Empty);
        if (_entry.IsFocused) Open();
    }

    bool Matches(string item, string text) => Filter?.Invoke(item, text) ?? item.Contains(text, StringComparison.CurrentCultureIgnoreCase);

    void Open()
    {
        if (!IsEnabled) return;
        BuildList();
        _popover.IsOpen = true;
        Refresh();
        // Bring the current value into view once the popover has laid out.
        var at = _rows.FindIndex(r => r.Item == SelectedItem);
        if (at >= 0) Dispatcher.Dispatch(() => _ = _scroll.ScrollToAsync(_rows[at].Cell, ScrollToPosition.MakeVisible, false));
    }

    double RowHeight => Density == Density.Compact ? Tokens.Dens.RowCompact : Platform.IsTouch ? Tokens.Sizes.Row : 36;

    void BuildList()
    {
        _list.Clear();
        _rows.Clear();
        var text = Text.Trim();
        foreach (var item in Items ?? [])
        {
            if (text.Length > 0 && !Matches(item, text)) continue;
            var label = new TextBlock(Tokens.Text.Body, Tokens.Key.Ink) { Margin = new Thickness(Tokens.Space.S12, 0) };
            var cell = new Cell(label);
            cell.Styler = c => StyleRow(c, label, item);
            cell.Clicked += (_, _) => Pick(item);
            SemanticProperties.SetDescription(cell, item);
            _list.Add(cell);
            _rows.Add((cell, label, item));
        }
        if (_rows.Count == 0) _list.Add(_empty);
        foreach (var (cell, label, item) in _rows) StyleRow(cell, label, item);
        _popover.Reposition();
    }

    void Pick(string item)
    {
        _picking = true;
        Text = item;
        _picking = false;
        SelectedItem = item;
        FormValueChanged?.Invoke(this, EventArgs.Empty);
        _popover.IsOpen = false;
    }

    void StyleRow(Cell cell, TextBlock label, string item)
    {
        var p = Themed.GetPalette(this);
        var selected = item == SelectedItem;
        cell.HeightRequest = RowHeight;
        cell.BackgroundColor = selected ? p[Tokens.Trait.SelectedBg(p)] : cell.Hovered ? p.Elevated : Colors.Transparent;
        label.Type = p.IsExtremo ? Tokens.Text.ExRowTitle : Tokens.Text.Body;
        label.LineHeight = -1;
        var ink = p[selected ? Tokens.Trait.SelectedFg(p) : Tokens.Key.Ink];
        label.Ink = null;
        label.TextColor = ink;

        // The matched run in accent-text; the rest in the row colour.
        var text = Text.Trim();
        var at = text.Length == 0 ? -1 : item.IndexOf(text, StringComparison.CurrentCultureIgnoreCase);
        if (at < 0 || selected)
        {
            label.FormattedText = null;
            label.Text = item;
            return;
        }
        label.FormattedText = new FormattedString
        {
            Spans =
            {
                new Span { Text = item[..at], TextColor = ink },
                new Span { Text = item.Substring(at, text.Length), TextColor = p.AccentText },
                new Span { Text = item[(at + text.Length)..], TextColor = ink },
            },
        };
    }

    protected override void Restyle()
    {
        var p = Palette;
        var focused = _entry.IsFocused;
        _label.Text = Label;
        _label.Type = Tokens.Trait.FieldLabel(p);
        _label.Ink = Tokens.Trait.FieldLabelInk(p);
        _label.IsVisible = !string.IsNullOrEmpty(Label);
        ((VerticalStackLayout)Content).Spacing = p.IsExtremo ? Tokens.Space.S8 : Tokens.Space.S6;

        _entry.Placeholder = Placeholder;
        _entry.IsEnabled = IsEnabled;
        _entry.TextColor = p[IsEnabled ? Tokens.Key.Ink : Tokens.Key.InkFaint];
        _entry.PlaceholderColor = p.InkFaint;
        _entry.Margin = new Thickness(p.IsExtremo ? 13 : Tokens.Space.S12, 0, 0, 0);
        _caret.Rotation = _popover.IsOpen ? 180 : 0;
        _caret.Ink = IsEnabled ? Tokens.Key.InkMuted : Tokens.Key.InkFaint;
        _empty.Type = p.IsExtremo ? Tokens.Text.ExMeta : Tokens.Text.Meta;

        var weight = focused ? 2 : Tokens.Stroke.Hairline;
        _frame.StrokeThickness = weight;
        _frame.Padding = new Thickness(2 - weight);
        _frame.HeightRequest = Density == Density.Compact ? Tokens.Dens.ControlCompact : p.IsExtremo ? Tokens.Sizes.Button : Tokens.Dens.ControlComfortable;
        _frame.FillInk = p.IsExtremo && IsEnabled ? Tokens.Key.Surface : null;
        _frame.StrokeInk = !IsEnabled ? Tokens.Key.Rule : IsInvalid ? Tokens.Trait.ErrorBorder(p) : focused || _popover.IsOpen ? Tokens.Key.AccentText : Tokens.Key.Line;
        _scroll.MaximumHeightRequest = Tokens.Trait.ListboxRows * RowHeight;
        foreach (var (cell, label, item) in _rows) StyleRow(cell, label, item);

        SemanticProperties.SetDescription(this, Label);
        SemanticProperties.SetHint(this, _popover.IsOpen ? $"{_rows.Count} suggestions" : "");
    }
}
