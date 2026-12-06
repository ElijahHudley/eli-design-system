// Depends on: Controls/Inputs/KeyInput.cs
namespace StudioEli;

/// <summary>
/// SplitPane divides two panes with a 1 px rule and a 9 px hit area (04b, desktop). Dragging or focusing the
/// divider shows a 2 px accent-text line; arrows resize by 16, Home and End collapse to the limits.
/// Nest SplitPanes for three or more panes.
/// </summary>
public class SplitPane : ThemedView
{
    public static readonly BindableProperty StartProperty = Prop<SplitPane, View?>(nameof(Start), null, structure: true);
    public static readonly BindableProperty EndProperty = Prop<SplitPane, View?>(nameof(End), null, structure: true);
    public static readonly BindableProperty IsVerticalProperty = Prop<SplitPane, bool>(nameof(IsVertical), false, structure: true);
    public static readonly BindableProperty PositionProperty = Prop<SplitPane, double>(nameof(Position), 240d, BindingMode.TwoWay,
        changed: (s, _, n) => s.PositionChanged?.Invoke(s, n));
    public static readonly BindableProperty MinStartProperty = Prop<SplitPane, double>(nameof(MinStart), 120d);
    public static readonly BindableProperty MinEndProperty = Prop<SplitPane, double>(nameof(MinEnd), 120d);

    /// <summary>The leading pane (top when vertical). Its size is Position.</summary>
    public View? Start { get => (View?)GetValue(StartProperty); set => SetValue(StartProperty, value); }
    /// <summary>The trailing pane; it takes the rest.</summary>
    public View? End { get => (View?)GetValue(EndProperty); set => SetValue(EndProperty, value); }
    /// <summary>Panes stacked top and bottom with a horizontal divider.</summary>
    public bool IsVertical { get => (bool)GetValue(IsVerticalProperty); set => SetValue(IsVerticalProperty, value); }
    /// <summary>Size of the start pane. Persist it to keep the layout between sessions.</summary>
    public double Position { get => (double)GetValue(PositionProperty); set => SetValue(PositionProperty, value); }
    public double MinStart { get => (double)GetValue(MinStartProperty); set => SetValue(MinStartProperty, value); }
    public double MinEnd { get => (double)GetValue(MinEndProperty); set => SetValue(MinEndProperty, value); }

    public event EventHandler<double>? PositionChanged;

    const double Hit = 9;
    const double KeyStep = 16;

    readonly Grid _grid = new();
    readonly Box _rule = new(Tokens.Key.Rule);
    readonly ContentView _handle = new() { BackgroundColor = Colors.Transparent };
    bool _dragging, _focused;
    double _dragFrom;

    public SplitPane()
    {
        _handle.Content = _rule;
        var pan = new PanGestureRecognizer();
        pan.PanUpdated += OnPan;
        _handle.GestureRecognizers.Add(pan);
        var pointer = new PointerGestureRecognizer();
        pointer.PointerPressed += (_, _) => KeyInput.PointerUsed();
        _handle.GestureRecognizers.Add(pointer);
        KeyInput.Attach(_handle, OnKey, f =>
        {
            _focused = f && KeyInput.LastInputWasKeyboard;
            Refresh();
        });
        Content = _grid;
        SizeChanged += (_, _) => Refresh();
        Ready();
    }

    double Extent => IsVertical ? Height : Width;
    double MaxStart => Math.Max(MinStart, Extent - MinEnd - Tokens.Stroke.Hairline);
    double Clamp(double v) => Extent <= 0 ? Math.Max(MinStart, v) : Math.Clamp(v, MinStart, MaxStart);

    void OnPan(object? sender, PanUpdatedEventArgs e)
    {
        switch (e.StatusType)
        {
            case GestureStatus.Started:
                _dragging = true;
                _dragFrom = Position;
                Refresh();
                break;
            case GestureStatus.Running:
                Position = Clamp(_dragFrom + (IsVertical ? e.TotalY : e.TotalX));
                break;
            default:
                _dragging = false;
                Refresh();
                break;
        }
    }

    bool OnKey(KeyPress k)
    {
        var back = IsVertical ? KeyName.Up : KeyName.Left;
        var forward = IsVertical ? KeyName.Down : KeyName.Right;
        double? next = k.Key == back ? Position - KeyStep
            : k.Key == forward ? Position + KeyStep
            : k.Key == KeyName.Home ? MinStart
            : k.Key == KeyName.End ? MaxStart
            : null;
        if (next is not { } v) return false;
        Position = Clamp(v);
        return true;
    }

    protected override void Rebuild()
    {
        _grid.Clear();
        _grid.RowDefinitions.Clear();
        _grid.ColumnDefinitions.Clear();
        if (IsVertical)
        {
            _grid.RowDefinitions = [new(Position), new(Tokens.Stroke.Hairline), new(GridLength.Star)];
            if (Start is { } s) _grid.Add(s, 0, 0);
            if (End is { } e) _grid.Add(e, 0, 2);
            _grid.Add(_handle, 0, 1);
        }
        else
        {
            _grid.ColumnDefinitions = [new(Position), new(Tokens.Stroke.Hairline), new(GridLength.Star)];
            if (Start is { } s) _grid.Add(s, 0, 0);
            if (End is { } e) _grid.Add(e, 2, 0);
            _grid.Add(_handle, 1, 0);
        }
    }

    protected override void Restyle()
    {
        var size = Clamp(Position);
        if (IsVertical)
        {
            if (_grid.RowDefinitions.Count == 3) _grid.RowDefinitions[0].Height = size;
            _handle.Margin = new Thickness(0, -(Hit - 1) / 2);
            _handle.WidthRequest = -1;
            _handle.HeightRequest = Hit;
        }
        else
        {
            if (_grid.ColumnDefinitions.Count == 3) _grid.ColumnDefinitions[0].Width = size;
            _handle.Margin = new Thickness(-(Hit - 1) / 2, 0);
            _handle.HeightRequest = -1;
            _handle.WidthRequest = Hit;
        }

        var active = _dragging || _focused;
        var weight = active ? Tokens.Stroke.Indicator : Tokens.Stroke.Hairline;
        _rule.Ink = active ? Tokens.Key.AccentText : Tokens.Key.Rule;
        _rule.WidthRequest = IsVertical ? -1 : weight;
        _rule.HeightRequest = IsVertical ? weight : -1;
        _rule.HorizontalOptions = IsVertical ? LayoutOptions.Fill : LayoutOptions.Center;
        _rule.VerticalOptions = IsVertical ? LayoutOptions.Center : LayoutOptions.Fill;

        SemanticProperties.SetDescription(_handle, "Resize");
        SemanticProperties.SetHint(_handle, $"{Math.Round(size)}");
    }
}
