// Depends on: Controls/Inputs/KeyInput.cs, Controls/Forms/IFormValueControl.cs, Controls/Layout/EqualColumns.cs
namespace StudioEli;

/// <summary>
/// Tabs switch between peer views of the same content (K07). A 2 px accent indicator slides under the current tab.
/// One tab stop: arrows move the selection, Home and End jump.
/// </summary>
public class Tabs : ThemedView
{
    public static readonly BindableProperty ItemsProperty = Prop<Tabs, IList<string>?>(nameof(Items), null, structure: true);
    public static readonly BindableProperty SelectedIndexProperty = Prop<Tabs, int>(nameof(SelectedIndex), 0, BindingMode.TwoWay,
        changed: (t, _, n) => { t.MoveIndicator(animated: true); t.SelectionChanged?.Invoke(t, n); });
    public static readonly BindableProperty DensityProperty = Prop<Tabs, Density>(nameof(Density), Density.Comfortable);
    public static readonly BindableProperty DetachedLastProperty = Prop<Tabs, bool>(nameof(DetachedLast), false, structure: true);

    public IList<string>? Items { get => (IList<string>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public int SelectedIndex { get => (int)GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }
    /// <summary>Pushes the last tab to the trailing edge, such as SETTINGS after the content tabs.</summary>
    public bool DetachedLast { get => (bool)GetValue(DetachedLastProperty); set => SetValue(DetachedLastProperty, value); }

    public event EventHandler<int>? SelectionChanged;

    static readonly TextStyle TabType = Tokens.Text.Body.Tracked(.18) with { LineHeight = 1 };

    readonly Grid _cells = new();
    readonly List<Cell> _list = [];
    readonly Box _indicator = new(Tokens.Key.Accent) { HeightRequest = Tokens.Stroke.Indicator, WidthRequest = 0, HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.End };
    readonly FocusRing _ring = new();

    public Tabs()
    {
        Content = new Grid { Children = { Box.HRule(Tokens.Key.RuleFaint), _cells, _indicator, _ring } };
        KeyInput.Attach(this, OnKey, _ring.Update);
        KeyInput.AddPointerReset(this);
        Ready();
    }

    /// <summary>The label style of a tab.</summary>
    protected virtual TextStyle CellType => TabType;

    /// <summary>Space either side of a tab label.</summary>
    protected virtual double CellPadding => Tokens.Space.S16;

    /// <summary>Height of the tab row for the density.</summary>
    protected virtual double CellHeight => Density == Density.Compact ? Tokens.Dens.ControlCompact : Tokens.Dens.ControlComfortable;

    bool OnKey(KeyPress k)
    {
        if (_list.Count == 0) return false;
        var rtl = (this as IView).FlowDirection == Microsoft.Maui.FlowDirection.RightToLeft;
        int? next = k.Key switch
        {
            KeyName.Right => SelectedIndex + (rtl ? -1 : 1),
            KeyName.Left => SelectedIndex + (rtl ? 1 : -1),
            KeyName.Home => 0,
            KeyName.End => _list.Count - 1,
            _ => null,
        };
        if (next is not { } n) return false;
        SelectedIndex = (n + _list.Count) % _list.Count;
        return true;
    }

    protected override void Rebuild()
    {
        _cells.Clear();
        _cells.ColumnDefinitions.Clear();
        _list.Clear();
        var items = Items ?? [];
        var column = 0;
        for (var i = 0; i < items.Count; i++)
        {
            if (DetachedLast && i == items.Count - 1 && i > 0)
            {
                _cells.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                column++;
            }
            var index = i;
            var label = new TextBlock(CellType, Tokens.Key.InkMuted, items[i]) { Margin = new Thickness(CellPadding, 0) };
            var cell = new Cell(label);
            cell.Clicked += (_, _) =>
            {
                KeyInput.PointerUsed();
                SelectedIndex = index;
            };
            cell.SizeChanged += (_, _) => MoveIndicator(animated: false);
            SemanticProperties.SetDescription(cell, items[i]);
            _cells.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            _cells.Add(cell, column++);
            _list.Add(cell);
        }
    }

    protected override void Restyle()
    {
        for (var i = 0; i < _list.Count; i++)
        {
            var cell = _list[i];
            cell.HeightRequest = CellHeight;
            var label = (TextBlock)cell.Content;
            label.Type = CellType;
            label.Ink = !IsEnabled ? Tokens.Key.InkFaint : i == SelectedIndex ? Tokens.Key.Ink : Tokens.Key.InkMuted;
            SemanticProperties.SetHint(cell, i == SelectedIndex ? $"Tab {i + 1} of {_list.Count}, selected" : $"Tab {i + 1} of {_list.Count}");
        }
    }

    void MoveIndicator(bool animated)
    {
        if (SelectedIndex < 0 || SelectedIndex >= _list.Count) return;
        var cell = _list[SelectedIndex];
        if (cell.Width <= 0) return;
        if (!animated || _indicator.WidthRequest <= 0)
        {
            this.AbortAnimation("se-tab-x");
            this.AbortAnimation("se-tab-w");
            _indicator.TranslationX = cell.X;
            _indicator.WidthRequest = cell.Width;
            return;
        }
        // Slides over dur-4 with ease-snap; under reduced motion it jumps.
        Motion.Run(this, "se-tab-x", _indicator.TranslationX, cell.X, Tokens.Dur.D4, Tokens.Ease.Snap, v => _indicator.TranslationX = v);
        Motion.Run(this, "se-tab-w", _indicator.WidthRequest, cell.Width, Tokens.Dur.D4, Tokens.Ease.Snap, v => _indicator.WidthRequest = v);
    }
}

/// <summary>SubTabs are the second tab level inside a view (K07): Label type, chip height, tighter padding, the same sliding indicator.</summary>
public class SubTabs : Tabs
{
    protected override TextStyle CellType => Tokens.Text.Label;
    protected override double CellPadding => Tokens.Space.S12;
    protected override double CellHeight => Density == Density.Compact ? Tokens.Dens.ChipCompact : Tokens.Dens.ChipComfortable;
}

/// <summary>
/// Segmented switches between 2 to 4 peer modes (K06, C-03). The fill takes the selected-bg trait (ink, or accent
/// in Extremo) and cross-fades; it never slides. Arrows move the selection.
/// </summary>
public class Segmented : ThemedView, IFormValueControl
{
    public static readonly BindableProperty ItemsProperty = Prop<Segmented, IList<string>?>(nameof(Items), null, structure: true);
    public static readonly BindableProperty SelectedIndexProperty = Prop<Segmented, int>(nameof(SelectedIndex), 0, BindingMode.TwoWay,
        changed: (s, _, n) =>
        {
            s.SelectionChanged?.Invoke(s, n);
            s.FormValueChanged?.Invoke(s, EventArgs.Empty);
        });
    public static readonly BindableProperty DensityProperty = Prop<Segmented, Density>(nameof(Density), Density.Comfortable);

    public IList<string>? Items { get => (IList<string>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public int SelectedIndex { get => (int)GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }

    public event EventHandler<int>? SelectionChanged;
    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    static readonly TextStyle SegmentType = Tokens.Text.ExLabel.Tracked(.2);

    readonly Panel _frame = new();
    readonly EqualColumns _grid = new();
    readonly List<(Cell Cell, Box Fill, TextBlock Label)> _segments = [];
    readonly FocusRing _ring = new();

    public Segmented()
    {
        _frame.Content = _grid;
        Content = new Grid { Children = { _frame, _ring } };
        KeyInput.Attach(this, OnKey, f =>
        {
            _ring.Update(f);
            if (!f) FormBlurred?.Invoke(this, EventArgs.Empty);
        });
        KeyInput.AddPointerReset(this);
        Ready();
    }

    object? IFormValueControl.FormValue
    {
        get => Items is { } items && SelectedIndex >= 0 && SelectedIndex < items.Count ? items[SelectedIndex] : null;
        set => SelectedIndex = value is string s && Items is { } items ? items.IndexOf(s) : 0;
    }

    bool IFormValueControl.IsInvalid { get => false; set { } }

    public bool FocusControl() => KeyInput.Focus(this);

    bool OnKey(KeyPress k)
    {
        if (_segments.Count == 0) return false;
        var rtl = (this as IView).FlowDirection == Microsoft.Maui.FlowDirection.RightToLeft;
        int? next = k.Key switch
        {
            KeyName.Right => SelectedIndex + (rtl ? -1 : 1),
            KeyName.Left => SelectedIndex + (rtl ? 1 : -1),
            KeyName.Home => 0,
            KeyName.End => _segments.Count - 1,
            _ => null,
        };
        if (next is not { } n) return false;
        SelectedIndex = Math.Clamp(n, 0, _segments.Count - 1);
        return true;
    }

    protected override void Rebuild()
    {
        _grid.Clear();
        _segments.Clear();
        var items = Items ?? [];
        for (var i = 0; i < items.Count; i++)
        {
            var index = i;
            var fill = new Box(Tokens.Key.Accent) { Opacity = 0 };
            var label = new TextBlock(SegmentType, Tokens.Key.InkMuted, items[i]) { HorizontalTextAlignment = TextAlignment.Center, Margin = new Thickness(Tokens.Space.S12, 0) };
            var content = new Grid { Children = { fill, label } };
            if (i > 0)
            {
                var rule = Box.VRule();
                rule.HorizontalOptions = LayoutOptions.Start;
                content.Add(rule);
            }
            var cell = new Cell(content);
            cell.Clicked += (_, _) => SelectedIndex = index;
            SemanticProperties.SetDescription(cell, items[i]);
            _grid.Add(cell);
            _segments.Add((cell, fill, label));
        }
    }

    protected override void Restyle()
    {
        var p = Palette;
        _frame.HeightRequest = Density == Density.Compact ? Tokens.Dens.ButtonCompact : 38;
        for (var i = 0; i < _segments.Count; i++)
        {
            var (cell, fill, label) = _segments[i];
            var on = i == SelectedIndex;
            fill.Ink = Tokens.Trait.SelectedBg(p);
            label.Ink = !IsEnabled ? Tokens.Key.InkFaint : on ? Tokens.Trait.SelectedFg(p) : Tokens.Key.InkMuted;
            Motion.Run(fill, "se-fill", fill.Opacity, on && IsEnabled ? 1 : 0, Tokens.Dur.D3, Easing.Linear, v => fill.Opacity = v, keepUnderReducedMotion: true);
            SemanticProperties.SetHint(cell, on ? "Selected" : "");
        }
    }
}

public record TabBarItem(IconKind Icon, string Label);

/// <summary>TabBar is the phone's primary navigation: 52 tall, a 17 px icon over a Mono 700 10 label.</summary>
public class TabBar : ThemedView
{
    public static readonly BindableProperty ItemsProperty = Prop<TabBar, IList<TabBarItem>?>(nameof(Items), null, structure: true);
    public static readonly BindableProperty SelectedIndexProperty = Prop<TabBar, int>(nameof(SelectedIndex), 0, BindingMode.TwoWay,
        changed: (t, _, n) => t.SelectionChanged?.Invoke(t, n));

    public IList<TabBarItem>? Items { get => (IList<TabBarItem>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public int SelectedIndex { get => (int)GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }

    public event EventHandler<int>? SelectionChanged;

    static readonly TextStyle TabType = Tokens.Text.ExLabel.Tracked(.22);

    readonly EqualColumns _grid = new() { HeightRequest = Tokens.Sizes.Tabbar };
    readonly Box _edge = Box.HRule();
    readonly List<(Cell Cell, Box Fill, Icon Icon, TextBlock Label)> _tabs = [];

    public TabBar()
    {
        _edge.VerticalOptions = LayoutOptions.Start;
        _edge.InputTransparent = true;
        Content = new Grid { Children = { _grid, _edge } };
        Ready();
    }

    protected override void Rebuild()
    {
        _grid.Clear();
        _tabs.Clear();
        var items = Items ?? [];
        for (var i = 0; i < items.Count; i++)
        {
            var index = i;
            var fill = new Box(Tokens.Key.Accent) { Opacity = 0 };
            var icon = new Icon(items[i].Icon);
            var label = new TextBlock(TabType, Tokens.Key.InkMuted, items[i].Label) { HorizontalTextAlignment = TextAlignment.Center, Margin = new Thickness(Tokens.Space.S8, 0) };
            var stack = new VerticalStackLayout { Spacing = 3, VerticalOptions = LayoutOptions.Center, Children = { icon, label } };
            var cell = new Cell(new Grid { Children = { fill, stack } });
            cell.Interaction = c => c.Press(stack, icon: true);
            cell.Clicked += (_, _) => SelectedIndex = index;
            SemanticProperties.SetDescription(cell, items[i].Label);
            _grid.Add(cell);
            _tabs.Add((cell, fill, icon, label));
        }
    }

    protected override void Restyle()
    {
        BackgroundColor = Palette.Bg;
        for (var i = 0; i < _tabs.Count; i++)
        {
            var (cell, fill, icon, label) = _tabs[i];
            var on = i == SelectedIndex;
            fill.Opacity = on ? 1 : 0;
            icon.Ink = label.Ink = on ? Tokens.Key.OnAccent : Tokens.Key.InkMuted;
            SemanticProperties.SetHint(cell, on ? "Selected" : "");
        }
    }
}
