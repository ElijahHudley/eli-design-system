// Depends on: Controls/Kit.cs.
namespace StudioEli;

/// <summary>
/// Drawer slides navigation or a folded panel in from the start edge (P02, M10): a bg panel up to 320 wide with a rule
/// on its open side, over the scrim token. Opens over sheet-open, closes over sheet-close; fades under reduced motion.
/// Tapping the scrim, swiping toward the start edge, or the close square closes it. Place it last in the page's root
/// grid, like BottomSheet.
/// </summary>
public class Drawer : ThemedView
{
    public static readonly BindableProperty IsOpenProperty = Prop<Drawer, bool>(nameof(IsOpen), false, BindingMode.TwoWay,
        changed: (d, _, n) => d.Animate(n));
    public static readonly BindableProperty HeaderProperty = Prop<Drawer, View?>(nameof(Header), null, structure: true);
    public static readonly BindableProperty ChildProperty = Prop<Drawer, View?>(nameof(Child), null, structure: true);
    public static readonly BindableProperty PanelWidthProperty = Prop<Drawer, double>(nameof(PanelWidth), 320d);

    public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    /// <summary>The consumer's mark or a title. The drawer has no logo of its own.</summary>
    public View? Header { get => (View?)GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    /// <summary>The drawer's content: a Sidebar in its full mode, ListRows, a panel.</summary>
    public View? Child { get => (View?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }
    /// <summary>Capped at 85 percent of the page.</summary>
    public double PanelWidth { get => (double)GetValue(PanelWidthProperty); set => SetValue(PanelWidthProperty, value); }

    public event EventHandler? Opened;
    public event EventHandler? Closed;

    readonly Box _scrim = new(Tokens.Key.Scrim) { Opacity = 0 };
    readonly Grid _panel = new() { HorizontalOptions = LayoutOptions.Start };
    readonly ContentView _header = new() { VerticalOptions = LayoutOptions.Center };
    readonly ContentView _child = new();
    readonly Box _edge = Box.VRule();

    public Drawer()
    {
        IsVisible = false;
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => IsOpen = false;
        _scrim.GestureRecognizers.Add(tap);
        DisplayParts.Decorative(_scrim);

        var close = DisplayParts.IconSquare(IconKind.Close, 32, "Close", () => IsOpen = false);
        var head = new Grid
        {
            ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)],
            Padding = new Thickness(Tokens.Space.S16, Tokens.Space.S8, Tokens.Space.S8, Tokens.Space.S8),
            MinimumHeightRequest = Tokens.Sizes.Header,
        };
        head.Add(_header, 0);
        head.Add(close, 1);
        var body = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star)] };
        body.Add(head, 0, 0);
        body.Add(Box.HRule(), 0, 1);
        body.Add(new ScrollView { Content = _child }, 0, 2);
        _edge.HorizontalOptions = LayoutOptions.End;
        _panel.Children.Add(new Box(Tokens.Key.Bg));
        _panel.Children.Add(body);
        _panel.Children.Add(_edge);

        var swipe = new SwipeGestureRecognizer { Direction = SwipeDirection.Left };
        swipe.Swiped += (_, _) => { if (FlowDirection != FlowDirection.RightToLeft) IsOpen = false; };
        var swipeRtl = new SwipeGestureRecognizer { Direction = SwipeDirection.Right };
        swipeRtl.Swiped += (_, _) => { if (FlowDirection == FlowDirection.RightToLeft) IsOpen = false; };
        _panel.GestureRecognizers.Add(swipe);
        _panel.GestureRecognizers.Add(swipeRtl);

        Content = new Grid { Children = { _scrim, _panel } };
        SizeChanged += (_, _) => Refresh();
        Ready();
    }

    double Travel => (_panel.Width > 0 ? _panel.Width : PanelWidth) * (FlowDirection == FlowDirection.RightToLeft ? 1 : -1);

    void Animate(bool open)
    {
        var reduced = Motion.Reduced;
        if (open)
        {
            IsVisible = true;
            _panel.Opacity = reduced ? 0 : 1;
            _panel.TranslationX = reduced ? 0 : Travel;
            Motion.Run(_scrim, "se-drawer-scrim", _scrim.Opacity, 1, reduced ? 200 : Tokens.Dur.SheetOpen, Tokens.Ease.Standard, v => _scrim.Opacity = v, keepUnderReducedMotion: true);
            Motion.Run(_panel, "se-drawer", 0, 1, reduced ? 200 : Tokens.Dur.SheetOpen, Tokens.Ease.Standard, v =>
            {
                if (reduced) _panel.Opacity = v;
                else _panel.TranslationX = (1 - v) * Travel;
            }, keepUnderReducedMotion: true, finished: () =>
            {
                SemanticScreenReader.Announce("Menu open");
                Opened?.Invoke(this, EventArgs.Empty);
            });
        }
        else
        {
            Motion.Run(_scrim, "se-drawer-scrim", _scrim.Opacity, 0, reduced ? 200 : Tokens.Dur.SheetClose, Easing.Linear, v => _scrim.Opacity = v, keepUnderReducedMotion: true);
            Motion.Run(_panel, "se-drawer", 0, 1, reduced ? 200 : Tokens.Dur.SheetClose, Tokens.Ease.Standard, v =>
            {
                if (reduced) _panel.Opacity = 1 - v;
                else _panel.TranslationX = v * Travel;
            }, keepUnderReducedMotion: true, finished: () =>
            {
                IsVisible = false;
                Closed?.Invoke(this, EventArgs.Empty);
            });
        }
    }

    protected override void Rebuild()
    {
        _header.Content = Header;
        _child.Content = Child;
    }

    protected override void Restyle()
    {
        _panel.WidthRequest = Width > 0 ? Math.Min(PanelWidth, Width * .85) : PanelWidth;
    }
}
