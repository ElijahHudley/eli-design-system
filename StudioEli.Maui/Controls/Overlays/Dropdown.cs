// Depends on: Controls/Overlays/Popover.cs, Controls/Overlays/OverlayHost.cs, Controls/Inputs/KeyInput.cs, Controls/Inputs/Symbol.cs, Controls/Forms/IFormValueControl.cs
namespace StudioEli;

/// <summary>
/// Dropdown picks one value from a list (K12): a field-like trigger with the value and a ▾, and a listbox in a
/// Popover at least as wide as the trigger. Keyboard focus stays on the trigger: Up / Down / Home / End move,
/// Enter or Space picks, Esc closes, a letter jumps to the next item starting with it.
/// </summary>
public class Dropdown : ThemedView, IFormValueControl
{
    public static readonly BindableProperty LabelProperty = Prop<Dropdown, string>(nameof(Label), "");
    public static readonly BindableProperty ItemsProperty = Prop<Dropdown, IList<string>?>(nameof(Items), null);
    public static readonly BindableProperty SelectedIndexProperty = Prop<Dropdown, int>(nameof(SelectedIndex), -1, BindingMode.TwoWay,
        changed: (d, _, n) =>
        {
            d.SelectionChanged?.Invoke(d, n);
            d.FormValueChanged?.Invoke(d, EventArgs.Empty);
        });
    public static readonly BindableProperty PlaceholderProperty = Prop<Dropdown, string>(nameof(Placeholder), "");
    public static readonly BindableProperty DensityProperty = Prop<Dropdown, Density>(nameof(Density), Density.Comfortable);
    public static readonly BindableProperty IsInvalidProperty = Prop<Dropdown, bool>(nameof(IsInvalid), false);
    public static readonly BindableProperty MinWidthProperty = Prop<Dropdown, double>(nameof(MinWidth), 0d);

    /// <summary>The field label above the trigger. Empty hides the row.</summary>
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public IList<string>? Items { get => (IList<string>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    /// <summary>Index of the chosen item, or -1 for none.</summary>
    public int SelectedIndex { get => (int)GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    /// <summary>Shown in ink-faint while nothing is chosen.</summary>
    public string Placeholder { get => (string)GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }
    public bool IsInvalid { get => (bool)GetValue(IsInvalidProperty); set => SetValue(IsInvalidProperty, value); }
    /// <summary>Minimum width of the trigger and the list.</summary>
    public double MinWidth { get => (double)GetValue(MinWidthProperty); set => SetValue(MinWidthProperty, value); }

    /// <summary>The chosen item, or null.</summary>
    public string? SelectedItem
    {
        get => Items is { } items && SelectedIndex >= 0 && SelectedIndex < items.Count ? items[SelectedIndex] : null;
        set => SelectedIndex = value is null || Items is null ? -1 : Items.IndexOf(value);
    }

    public event EventHandler<int>? SelectionChanged;
    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    readonly TextBlock _label = new(Tokens.Text.Label, Tokens.Key.InkMuted);
    readonly Panel _frame = new();
    readonly TextBlock _value = new(Tokens.Text.Body);
    readonly Symbol _caret = new(SymbolKind.Caret, 10, Tokens.Key.InkMuted);
    readonly Cell _trigger;
    readonly FocusRing _ring = new();
    readonly Popover _popover = new() { MatchAnchorWidth = true };
    readonly VerticalStackLayout _list = new();
    readonly ScrollView _scroll;
    readonly List<(Cell Cell, TextBlock Label)> _rows = [];
    int _highlight = -1;

    public Dropdown()
    {
        var row = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = Tokens.Space.S12, Padding = new Thickness(Tokens.Space.S12, 0) };
        row.Add(_value, 0);
        row.Add(_caret, 1);
        _frame.Content = row;
        _trigger = new Cell(new Grid { Children = { _frame, _ring } }) { Styler = _ => Refresh() };
        _trigger.Clicked += (_, _) => SetOpen(!_popover.IsOpen);

        _scroll = new ScrollView { Content = _list };
        _popover.Content = _scroll;
        _popover.Anchor = _frame;
        _popover.Closed += (_, _) =>
        {
            _highlight = -1;
            Refresh();
        };

        Content = new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { _label, _trigger } };
        KeyInput.Attach(this, OnKey, focused =>
        {
            _ring.Update(focused);
            if (!focused)
            {
                _popover.IsOpen = false;
                FormBlurred?.Invoke(this, EventArgs.Empty);
            }
        });
        KeyInput.AddPointerReset(this);
        Ready();
    }

    object? IFormValueControl.FormValue { get => SelectedItem; set => SelectedItem = value as string; }

    public bool FocusControl() => KeyInput.Focus(this);

    void SetOpen(bool open)
    {
        if (open == _popover.IsOpen || !IsEnabled) return;
        if (open)
        {
            BuildList();
            _highlight = SelectedIndex;
            StyleRows();
            _popover.IsOpen = true;
            // After the popover has laid out, so the scroll offset is real.
            if (_highlight >= 0) Dispatcher.Dispatch(() => ScrollTo(_highlight));
        }
        else _popover.IsOpen = false;
        Refresh();
    }

    void BuildList()
    {
        _list.Clear();
        _rows.Clear();
        var items = Items ?? [];
        for (var i = 0; i < items.Count; i++)
        {
            var index = i;
            var label = new TextBlock(Tokens.Text.Body, Tokens.Key.Ink, items[i]) { Margin = new Thickness(Tokens.Space.S12, 0) };
            var cell = new Cell(label) { Styler = _ => StyleRow(index) };
            cell.Clicked += (_, _) => Pick(index);
            SemanticProperties.SetDescription(cell, items[i]);
            _list.Add(cell);
            _rows.Add((cell, label));
        }
    }

    void Pick(int index)
    {
        SelectedIndex = index;
        SetOpen(false);
        KeyInput.Focus(this);
    }

    void StyleRows()
    {
        for (var i = 0; i < _rows.Count; i++) StyleRow(i);
    }

    void StyleRow(int i)
    {
        if (i >= _rows.Count) return;
        var p = Palette;
        var (cell, label) = _rows[i];
        var selected = i == SelectedIndex;
        var hot = i == _highlight || cell.Hovered;
        cell.HeightRequest = RowHeight;
        cell.BackgroundColor = selected ? p[Tokens.Trait.SelectedBg(p)] : hot ? p.Elevated : Colors.Transparent;
        label.Type = p.IsExtremo ? Tokens.Text.ExRowTitle : Tokens.Text.Body;
        label.LineHeight = -1;
        label.Ink = selected ? Tokens.Trait.SelectedFg(p) : Tokens.Key.Ink;
        SemanticProperties.SetHint(cell, selected ? "Selected" : "");
    }

    double RowHeight => Density == Density.Compact ? Tokens.Dens.RowCompact : Platform.IsTouch ? Tokens.Sizes.Row : 36;

    void ScrollTo(int i)
    {
        if (i >= 0 && i < _rows.Count) _ = _scroll.ScrollToAsync(_rows[i].Cell, ScrollToPosition.MakeVisible, false);
    }

    void Move(int to)
    {
        var count = Items?.Count ?? 0;
        if (count == 0) return;
        to = Math.Clamp(to, 0, count - 1);
        if (!_popover.IsOpen)
        {
            SelectedIndex = to;
            return;
        }
        var old = _highlight;
        _highlight = to;
        StyleRow(old);
        StyleRow(to);
        ScrollTo(to);
    }

    bool OnKey(KeyPress k)
    {
        var open = _popover.IsOpen;
        var current = open ? _highlight : SelectedIndex;
        var count = Items?.Count ?? 0;
        switch (k.Key)
        {
            case KeyName.Down when k.Alt && !open:
                SetOpen(true);
                return true;
            case KeyName.Down:
                Move(current + 1);
                return true;
            case KeyName.Up:
                Move(current < 0 ? count - 1 : current - 1);
                return true;
            case KeyName.Home:
                Move(0);
                return true;
            case KeyName.End:
                Move(count - 1);
                return true;
            case KeyName.Enter or KeyName.Space:
                if (open && _highlight >= 0) Pick(_highlight);
                else SetOpen(!open);
                return true;
            case KeyName.Escape when open:
                SetOpen(false);
                return true;
            case KeyName.Tab when open:
                SetOpen(false);
                return false;
        }
        if (k.Char is { } c && !char.IsWhiteSpace(c) && Items is { Count: > 0 } items)
        {
            // Type-ahead: the next item after the current one that starts with the letter.
            for (var n = 1; n <= items.Count; n++)
            {
                var i = (Math.Max(current, -1) + n + items.Count) % items.Count;
                if (items[i].StartsWith(c.ToString(), StringComparison.CurrentCultureIgnoreCase))
                {
                    Move(i);
                    return true;
                }
            }
        }
        return false;
    }

    protected override void Restyle()
    {
        var p = Palette;
        var open = _popover.IsOpen;
        _label.Text = Label;
        _label.Type = Tokens.Trait.FieldLabel(p);
        _label.Ink = Tokens.Trait.FieldLabelInk(p);
        _label.IsVisible = !string.IsNullOrEmpty(Label);
        ((VerticalStackLayout)Content).Spacing = p.IsExtremo ? Tokens.Space.S8 : Tokens.Space.S6;

        var item = SelectedItem;
        _value.Text = item ?? Placeholder;
        _value.Type = p.IsExtremo ? Tokens.Text.ExRowTitle : Tokens.Text.Body;
        // Single line: Body's 1.6 leading would push the text below centre on Apple platforms.
        _value.LineHeight = -1;
        _value.Ink = !IsEnabled || item is null ? Tokens.Key.InkFaint : Tokens.Key.Ink;
        _caret.Ink = IsEnabled ? Tokens.Key.InkMuted : Tokens.Key.InkFaint;
        _caret.Rotation = open ? 180 : 0;

        _frame.HeightRequest = Density == Density.Compact ? Tokens.Dens.ControlCompact : p.IsExtremo ? Tokens.Sizes.Button : Tokens.Dens.ControlComfortable;
        _frame.MinimumWidthRequest = MinWidth;
        _frame.FillInk = !IsEnabled ? null : _trigger.Hovered ? Tokens.Key.Elevated : p.IsExtremo ? Tokens.Key.Surface : null;
        _frame.StrokeInk = !IsEnabled ? Tokens.Key.Rule : IsInvalid ? Tokens.Trait.ErrorBorder(p) : open ? Tokens.Key.AccentText : Tokens.Key.Line;
        _trigger.IsEnabled = IsEnabled;
        _scroll.MinimumWidthRequest = MinWidth;
        _scroll.MaximumHeightRequest = Tokens.Trait.ListboxRows * RowHeight;
        if (open) StyleRows();

        SemanticProperties.SetDescription(_trigger, string.IsNullOrEmpty(Label) ? item ?? Placeholder : $"{Label}, {item ?? Placeholder}");
        SemanticProperties.SetHint(_trigger, open ? "Expanded" : "Collapsed");
    }
}
