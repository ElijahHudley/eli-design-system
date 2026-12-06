// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// DesktopTopBar heads the content column of a desktop app (P06, D31): a tracked breadcrumb line over the page title on
/// the start side; a center slot (search); trailing views (a sync state, actions). 48 tall at minimum over a line rule.
/// </summary>
public class DesktopTopBar : ThemedView
{
    public static readonly BindableProperty TitleProperty = Prop<DesktopTopBar, string?>(nameof(Title), null);
    public static readonly BindableProperty TrailProperty = Prop<DesktopTopBar, string?>(nameof(Trail), null);
    public static readonly BindableProperty CenterProperty = Prop<DesktopTopBar, View?>(nameof(Center), null, structure: true);
    public static readonly BindableProperty TrailingProperty = Prop<DesktopTopBar, IList<View>?>(nameof(Trailing), null, structure: true);

    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>The path above the title: BOOKINGS · REQUESTS. A Breadcrumb in Center replaces it when steps are links.</summary>
    public string? Trail { get => (string?)GetValue(TrailProperty); set => SetValue(TrailProperty, value); }
    public View? Center { get => (View?)GetValue(CenterProperty); set => SetValue(CenterProperty, value); }
    public IList<View>? Trailing { get => (IList<View>?)GetValue(TrailingProperty); set => SetValue(TrailingProperty, value); }

    readonly TextBlock _trail = new(Tokens.Text.Meta, Tokens.Key.InkFaint);
    readonly TextBlock _title = new(Tokens.Text.DisplayM.At(20));
    readonly ContentView _center = new() { VerticalOptions = LayoutOptions.Center };
    readonly HorizontalStackLayout _trailing = new() { Spacing = Tokens.Space.S12, VerticalOptions = LayoutOptions.Center };

    public DesktopTopBar()
    {
        var text = new VerticalStackLayout { Spacing = Tokens.Space.S2, VerticalOptions = LayoutOptions.Center, Children = { _trail, _title } };
        var grid = new Grid
        {
            ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)],
            ColumnSpacing = Tokens.Space.S16,
            Padding = new Thickness(Tokens.Space.S16, Tokens.Space.S8),
            MinimumHeightRequest = Tokens.Measure.TopBar,
        };
        grid.Add(text, 0);
        grid.Add(_center, 1);
        grid.Add(_trailing, 2);
        SemanticProperties.SetHeadingLevel(_title, SemanticHeadingLevel.Level1);
        Content = new Grid { Children = { new Box(Tokens.Key.Bg), grid, Box.HRule(Tokens.Key.Line) } };
        Ready();
    }

    protected override void Rebuild()
    {
        _center.Content = Center;
        _center.IsVisible = Center is not null;
        _trailing.Clear();
        foreach (var view in Trailing ?? []) _trailing.Add(view);
    }

    protected override void Restyle()
    {
        _title.Type = Palette.IsExtremo ? Tokens.Text.ExCardTitle.At(18) : Tokens.Text.DisplayM.At(20);
        _title.Text = Title;
        _trail.Text = Trail;
        _trail.IsVisible = !string.IsNullOrEmpty(Trail);
    }
}

/// <summary>
/// TitleStrip is the Extremo custom window title strip (extremo 04 §2.6): 32 tall on chrome, a leading slot for the
/// consumer's mark, a tracked window title centred, and trailing views. Leave room for the platform's own window
/// buttons with LeadingInset. The strip draws no window controls of its own.
/// </summary>
public class TitleStrip : ThemedView
{
    public static readonly BindableProperty TitleProperty = Prop<TitleStrip, string?>(nameof(Title), null);
    public static readonly BindableProperty LeadingProperty = Prop<TitleStrip, View?>(nameof(Leading), null, structure: true);
    public static readonly BindableProperty TrailingProperty = Prop<TitleStrip, View?>(nameof(Trailing), null, structure: true);
    public static readonly BindableProperty LeadingInsetProperty = Prop<TitleStrip, double>(nameof(LeadingInset), 0d);

    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public View? Leading { get => (View?)GetValue(LeadingProperty); set => SetValue(LeadingProperty, value); }
    public View? Trailing { get => (View?)GetValue(TrailingProperty); set => SetValue(TrailingProperty, value); }
    /// <summary>Space kept clear at the start for the platform window buttons: about 72 on Mac Catalyst.</summary>
    public double LeadingInset { get => (double)GetValue(LeadingInsetProperty); set => SetValue(LeadingInsetProperty, value); }

    readonly Grid _grid = new() { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto), new(GridLength.Star)] };
    readonly ContentView _leading = new() { HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Center };
    readonly ContentView _trailing = new() { HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _title = new(Tokens.Text.ExLabel, Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.Center };

    public TitleStrip()
    {
        _grid.Add(_leading, 0);
        _grid.Add(_title, 1);
        _grid.Add(_trailing, 2);
        Content = new Grid { HeightRequest = Tokens.Measure.TitleStrip, Children = { new Box(Tokens.Key.Chrome), _grid, Box.HRule() } };
        Ready();
    }

    protected override void Rebuild()
    {
        _leading.Content = Leading;
        _trailing.Content = Trailing;
    }

    protected override void Restyle()
    {
        _grid.Padding = new Thickness(Tokens.Space.S12 + LeadingInset, 0, Tokens.Space.S12, 0);
        _title.Text = Title;
    }
}
