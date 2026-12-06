// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// PanelShell lays out a desktop workspace (P07, SOURCE 06 grids): an optional left panel (272), the main column, an
/// optional right panel (336) and an optional filmstrip (112) along the bottom, split by hairlines. Below the full
/// breakpoint (1024) the right panel folds away; below compact (720) the left panel does too. The consumer reopens a
/// folded panel in a Drawer.
/// </summary>
public class PanelShell : ThemedView
{
    public static readonly BindableProperty LeftProperty = Prop<PanelShell, View?>(nameof(Left), null, structure: true);
    public static readonly BindableProperty MainProperty = Prop<PanelShell, View?>(nameof(Main), null, structure: true);
    public static readonly BindableProperty RightProperty = Prop<PanelShell, View?>(nameof(Right), null, structure: true);
    public static readonly BindableProperty BottomProperty = Prop<PanelShell, View?>(nameof(Bottom), null, structure: true);
    public static readonly BindableProperty IsLeftOpenProperty = Prop<PanelShell, bool>(nameof(IsLeftOpen), true);
    public static readonly BindableProperty IsRightOpenProperty = Prop<PanelShell, bool>(nameof(IsRightOpen), true);

    public View? Left { get => (View?)GetValue(LeftProperty); set => SetValue(LeftProperty, value); }
    public View? Main { get => (View?)GetValue(MainProperty); set => SetValue(MainProperty, value); }
    public View? Right { get => (View?)GetValue(RightProperty); set => SetValue(RightProperty, value); }
    /// <summary>A filmstrip or timeline under the main column.</summary>
    public View? Bottom { get => (View?)GetValue(BottomProperty); set => SetValue(BottomProperty, value); }
    public bool IsLeftOpen { get => (bool)GetValue(IsLeftOpenProperty); set => SetValue(IsLeftOpenProperty, value); }
    public bool IsRightOpen { get => (bool)GetValue(IsRightOpenProperty); set => SetValue(IsRightOpenProperty, value); }

    /// <summary>Whether each panel shows at the current width and open state.</summary>
    public bool ShowsLeft { get; private set; }
    public bool ShowsRight { get; private set; }

    /// <summary>The folded panels changed with the width.</summary>
    public event EventHandler? PanelsChanged;

    readonly Grid _grid = new()
    {
        ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)],
        RowDefinitions = [new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)],
    };
    readonly ContentView _left = new() { WidthRequest = Tokens.Measure.PanelLeft };
    readonly ContentView _main = new();
    readonly ContentView _right = new() { WidthRequest = Tokens.Measure.PanelRight };
    readonly ContentView _bottom = new() { HeightRequest = Tokens.Measure.Filmstrip };
    readonly Box _leftRule = Box.VRule(), _rightRule = Box.VRule(), _bottomRule = Box.HRule();

    public PanelShell()
    {
        _grid.Add(_left, 0, 0);
        Grid.SetRowSpan(_left, 3);
        _grid.Add(_leftRule, 1, 0);
        Grid.SetRowSpan(_leftRule, 3);
        _grid.Add(_main, 2, 0);
        _grid.Add(_bottomRule, 2, 1);
        _grid.Add(_bottom, 2, 2);
        _grid.Add(_rightRule, 3, 0);
        Grid.SetRowSpan(_rightRule, 3);
        _grid.Add(_right, 4, 0);
        Grid.SetRowSpan(_right, 3);
        _bottomRule.VerticalOptions = LayoutOptions.Fill;
        Content = _grid;
        SizeChanged += (_, _) => Restyle();
        Ready();
    }

    protected override void Rebuild()
    {
        _left.Content = Left;
        _main.Content = Main;
        _right.Content = Right;
        _bottom.Content = Bottom;
    }

    protected override void Restyle()
    {
        var w = Width > 0 ? Width : Tokens.Bp.Wide;
        var left = Left is not null && IsLeftOpen && w >= Tokens.Bp.Compact;
        var right = Right is not null && IsRightOpen && w >= Tokens.Bp.Full;
        _left.IsVisible = _leftRule.IsVisible = left;
        _right.IsVisible = _rightRule.IsVisible = right;
        _bottom.IsVisible = _bottomRule.IsVisible = Bottom is not null;
        if (left == ShowsLeft && right == ShowsRight) return;
        ShowsLeft = left;
        ShowsRight = right;
        PanelsChanged?.Invoke(this, EventArgs.Empty);
    }
}
