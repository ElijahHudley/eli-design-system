// Depends on: Controls/Kit.cs, Controls/Motifs/Artwork.cs, Controls/Media/DancingEq.cs, Controls/Actions.cs (TransportButton).
namespace StudioEli;

/// <summary>
/// MiniPlayer is the phone's docked player (extremo C-04): 60 tall over the tab bar, a 2 px accent progress line along
/// its top, 40 px artwork, title and artist with the dancing EQ, then play or pause and next. Pressing the body raises
/// Expanded (open NowPlaying). Presentational.
/// </summary>
public class MiniPlayer : Pressable
{
    public static readonly BindableProperty TitleProperty = Prop<MiniPlayer, string?>(nameof(Title), null);
    public static readonly BindableProperty ArtistProperty = Prop<MiniPlayer, string?>(nameof(Artist), null);
    public static readonly BindableProperty CodeProperty = Prop<MiniPlayer, string?>(nameof(Code), null);
    public static readonly BindableProperty SourceProperty = Prop<MiniPlayer, ImageSource?>(nameof(Source), null);
    public static readonly BindableProperty IsPlayingProperty = Prop<MiniPlayer, bool>(nameof(IsPlaying), false);
    public static readonly BindableProperty ProgressProperty = Prop<MiniPlayer, double>(nameof(Progress), 0d);

    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Artist { get => (string?)GetValue(ArtistProperty); set => SetValue(ArtistProperty, value); }
    /// <summary>The track's entity code: picks the artwork tint.</summary>
    public string? Code { get => (string?)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    public ImageSource? Source { get => (ImageSource?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    public bool IsPlaying { get => (bool)GetValue(IsPlayingProperty); set => SetValue(IsPlayingProperty, value); }
    /// <summary>0 to 1 through the track.</summary>
    public double Progress { get => (double)GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }

    public event EventHandler? PlayPauseClicked;
    public event EventHandler? NextClicked;
    /// <summary>The body was pressed: open the full player.</summary>
    public event EventHandler? Expanded;

    readonly ArtworkStack _art = new() { WidthRequest = 40, HeightRequest = 40, HasWedge = false, HasDither = false, VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _title = new(Tokens.Text.ExRowTitle) { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    readonly TextBlock _artist = new(Tokens.Text.ExMeta.Tracked(.08), Tokens.Key.InkMuted) { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    readonly DancingEq _eq = new();
    readonly TransportButton _play = new() { IsFilled = true, Size = 36 };
    readonly TransportButton _next = new() { Icon = IconKind.Next, Size = 32 };
    readonly Canvas _progress = new() { HeightRequest = Tokens.Stroke.Indicator, VerticalOptions = LayoutOptions.Start };
    readonly Grid _body;

    public MiniPlayer()
    {
        _play.Clicked += (_, _) => PlayPauseClicked?.Invoke(this, EventArgs.Empty);
        _next.Clicked += (_, _) => NextClicked?.Invoke(this, EventArgs.Empty);
        _progress.Paint = (canvas, rect, p) =>
        {
            canvas.FillColor = p.Rule;
            canvas.FillRectangle(rect);
            var w = rect.Width * (float)Math.Clamp(Progress, 0, 1);
            canvas.FillColor = p.Accent;
            canvas.FillRectangle(FlowDirection == FlowDirection.RightToLeft ? rect.Right - w : rect.Left, rect.Top, w, rect.Height);
        };
        var titleRow = new HorizontalStackLayout { Spacing = Tokens.Space.S6, Children = { _eq, _title } };
        var text = new VerticalStackLayout { Spacing = Tokens.Space.S2, VerticalOptions = LayoutOptions.Center, Children = { titleRow, _artist } };
        _body = new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)],
            ColumnSpacing = Tokens.Space.S10,
            Padding = new Thickness(Tokens.Space.S10, 0, Tokens.Space.S6, 0),
        };
        _body.Add(_art, 0);
        _body.Add(text, 1);
        _body.Add(_play, 2);
        _body.Add(_next, 3);
        Content = new Grid { HeightRequest = Tokens.Sizes.Miniplayer, Children = { new Box(Tokens.Key.Elevated), _body, _progress } };
        Ready();
    }

    protected override void OnClicked() => Expanded?.Invoke(this, EventArgs.Empty);

    protected override void OnInteraction(bool pressChanged, bool hoverChanged)
    {
        if (pressChanged) Feedback(_body);
    }

    protected override void Restyle()
    {
        _art.Source = Source;
        _art.TintId = Code ?? Title;
        _title.Text = Title;
        _artist.Text = Artist;
        _eq.IsPlaying = IsPlaying;
        _eq.IsVisible = IsPlaying;
        _play.Icon = IsPlaying ? IconKind.Pause : IconKind.Play;
        _play.IsPlaying = IsPlaying;
        _progress.Invalidate();
        SemanticProperties.SetDescription(this, string.Join(", ", new[] { Title, Artist }.Where(s => !string.IsNullOrEmpty(s))));
        SemanticProperties.SetHint(this, (IsPlaying ? "Playing. " : "Paused. ") + "Opens the player");
    }
}
