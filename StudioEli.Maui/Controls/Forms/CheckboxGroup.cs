// Depends on: Controls/Inputs/Checkbox.cs, Controls/Forms/IFormValueControl.cs
namespace StudioEli;

/// <summary>
/// CheckboxGroup picks any number of options from a short list (shared/07). An optional parent box checks or clears
/// all and shows the mixed state. The label is the group's accessible name.
/// </summary>
public class CheckboxGroup : ThemedView, IFormValueControl
{
    public static readonly BindableProperty LabelProperty = Prop<CheckboxGroup, string>(nameof(Label), "");
    public static readonly BindableProperty ItemsProperty = Prop<CheckboxGroup, IList<string>?>(nameof(Items), null, structure: true);
    public static readonly BindableProperty SelectedItemsProperty = Prop<CheckboxGroup, IList<string>?>(nameof(SelectedItems), null, BindingMode.TwoWay,
        changed: (g, _, _) => g.Sync());
    public static readonly BindableProperty SelectAllTextProperty = Prop<CheckboxGroup, string?>(nameof(SelectAllText), null, structure: true);
    public static readonly BindableProperty IsInvalidProperty = Prop<CheckboxGroup, bool>(nameof(IsInvalid), false);
    public static readonly BindableProperty OrientationProperty = Prop<CheckboxGroup, StackOrientation>(nameof(Orientation), StackOrientation.Vertical, structure: true);

    /// <summary>The group name, shown in the label style above the boxes. Leave empty inside a FormField.</summary>
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public IList<string>? Items { get => (IList<string>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    /// <summary>The checked items, in Items order. A new list is assigned on every change.</summary>
    public IList<string>? SelectedItems { get => (IList<string>?)GetValue(SelectedItemsProperty); set => SetValue(SelectedItemsProperty, value); }
    /// <summary>Label of the parent box that checks or clears all, or null for none.</summary>
    public string? SelectAllText { get => (string?)GetValue(SelectAllTextProperty); set => SetValue(SelectAllTextProperty, value); }
    public bool IsInvalid { get => (bool)GetValue(IsInvalidProperty); set => SetValue(IsInvalidProperty, value); }
    public StackOrientation Orientation { get => (StackOrientation)GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }

    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    readonly TextBlock _label = new(Tokens.Text.Label, Tokens.Key.InkMuted);
    readonly ContentView _slot = new();
    readonly List<Checkbox> _boxes = [];
    Checkbox? _all;
    bool _syncing;

    public CheckboxGroup()
    {
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { _label, _slot } };
        Ready();
    }

    object? IFormValueControl.FormValue
    {
        get => SelectedItems?.ToList() ?? [];
        set => SelectedItems = value is IEnumerable<string> items ? items.ToList() : [];
    }

    public bool FocusControl() => _boxes.Count > 0 && (_all ?? _boxes[0]).FocusControl();

    protected override void Rebuild()
    {
        _boxes.Clear();
        _all = null;
        Layout stack = Orientation == StackOrientation.Vertical
            ? new VerticalStackLayout()
            : new HorizontalStackLayout { Spacing = Tokens.Space.S20 };

        if (!string.IsNullOrEmpty(SelectAllText))
        {
            _all = new Checkbox { Label = SelectAllText };
            _all.CheckedChanged += (_, _) =>
            {
                if (_syncing) return;
                SelectedItems = _all.IsChecked ? (Items ?? []).ToList() : [];
                FormValueChanged?.Invoke(this, EventArgs.Empty);
            };
            stack.Add(_all);
        }

        foreach (var item in Items ?? [])
        {
            var box = new Checkbox { Label = item };
            if (_all is not null && Orientation == StackOrientation.Vertical) box.Margin = new Thickness(Tokens.Space.S24, 0, 0, 0);
            box.CheckedChanged += (_, _) =>
            {
                if (_syncing) return;
                SelectedItems = _boxes.Where(b => b.IsChecked).Select(b => b.Label).ToList();
                FormValueChanged?.Invoke(this, EventArgs.Empty);
            };
            box.FormBlurred += (_, _) => FormBlurred?.Invoke(this, EventArgs.Empty);
            _boxes.Add(box);
            stack.Add(box);
        }
        _slot.Content = stack;
        Sync();
    }

    void Sync()
    {
        _syncing = true;
        var selected = SelectedItems ?? [];
        foreach (var box in _boxes) box.IsChecked = selected.Contains(box.Label);
        if (_all is not null)
        {
            var count = _boxes.Count(b => b.IsChecked);
            _all.IsChecked = count > 0 && count == _boxes.Count;
            _all.IsIndeterminate = count > 0 && count < _boxes.Count;
        }
        _syncing = false;
    }

    protected override void Restyle()
    {
        var p = Palette;
        _label.Text = Label;
        _label.Type = Tokens.Trait.FieldLabel(p);
        _label.Ink = Tokens.Trait.FieldLabelInk(p);
        _label.IsVisible = !string.IsNullOrEmpty(Label);
        foreach (var box in _boxes) box.IsInvalid = IsInvalid;
        if (_all is not null) _all.IsInvalid = IsInvalid;
    }
}
