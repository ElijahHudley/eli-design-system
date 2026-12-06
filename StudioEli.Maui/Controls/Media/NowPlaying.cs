// Depends on: Controls/Kit.cs, Controls/Motifs/Artwork.cs, Controls/Media/Transport.cs, Controls/Media/Scrubber.cs, Controls/Media/VolumeRow.cs, Controls/Media/OutputSwitch.cs.
namespace StudioEli;

/// <summary>
/// NowPlaying is the full player sheet (extremo C-08, AB-04): it rises from 103 percent to 0 over 550 ms while the art
/// grows from .9 to 1 over 600 ms; the art then floats ±7 px over 6.5 s. Under it: code and album, the title in display
/// type, the artist, the Scrubber, the large Transport, the VolumeRow, the OutputSwitch and an up-next line. Close with
/// the chevron square or a swipe down. Under reduced motion it fades and the art stays still. Place it last in the
/// page's root grid, like BottomSheet. The parts are exposed so the consumer wires them to its player.
/// </summary>
public class NowPlaying : ThemedView
{
    public static readonly BindableProperty IsOpenProperty = Prop<NowPlaying, bool>(nameof(IsOpen), false, BindingMode.TwoWay,
        changed: (n, _, open) => n.Animate(open));
    public static readonly BindableProperty TitleProperty = Prop<NowPlaying, string?>(nameof(Title), null);
    public static readonly BindableProperty ArtistProperty = Prop<NowPlaying, string?>(nameof(Artist), null);
    public static readonly BindableProperty AlbumProperty = Prop<NowPlaying, string?>(nameof(Album), null);
    public static readonly BindableProperty CodeProperty = Prop<NowPlaying, string?>(nameof(Code), null);
    public static readonly BindableProperty NumeralProperty = Prop<NowPlaying, string?>(nameof(Numeral), null);
    public static readonly BindableProperty SourceProperty = Prop<NowPlaying, ImageSource?>(nameof(Source), null);
    public static readonly BindableProperty UpNextProperty = Prop<NowPlaying, string?>(nameof(UpNext), null);
    public static readonly BindableProperty IsPlayingProperty = Prop<NowPlaying, bool>(nameof(IsPlaying), false);

    public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Artist { get => (string?)GetValue(ArtistProperty); set => SetValue(ArtistProperty, value); }
    public string? Album { get => (string?)GetValue(AlbumProperty); set => SetValue(AlbumProperty, value); }
    /// <summary>The track's entity code: shown on the art and picks its tint.</summary>
    public string? Code { get => (string?)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    public string? Numeral { get => (string?)GetValue(NumeralProperty); set => SetValue(NumeralProperty, value); }
    public ImageSource? Source { get => (ImageSource?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    /// <summary>The next track: Low Light · Orbit.</summary>
    public string? UpNext { get => (string?)GetValue(UpNextProperty); set => SetValue(UpNextProperty, value); }
    /// <summary>Sets the transport and the float together.</summary>
    public bool IsPlaying { get => (bool)GetValue(IsPlayingProperty); set => SetValue(IsPlayingProperty, value); }

    public Transport Transport { get; } = new() { Size = TransportSize.Large };
    public Scrubber Scrubber { get; } = new();
    public VolumeRow Volume { get; } = new();
    public OutputSwitch Output { get; } = new();

    public event EventHandler? Opened;
    public event EventHandler? Closed;
    /// <summary>The up-next line was pressed: show the queue.</summary>
    public event EventHandler? QueueClicked;

    readonly Grid _sheet = [];
    readonly ArtworkStack _art = new() { NumeralSize = 120, WedgeSize = 44, HorizontalOptions = LayoutOptions.Center };
    readonly TextBlock _code = new(Tokens.Text.ExLabel, Tokens.Key.AccentText);
    readonly TextBlock _title = new(Tokens.Text.ExDisplayM) { HorizontalTextAlignment = TextAlignment.Start };
    readonly TextBlock _artist = new(Tokens.Text.ExMeta.Tracked(.2), Tokens.Key.InkMuted);
    readonly TextBlock _upNext = new(Tokens.Text.ExMeta.Tracked(.12), Tokens.Key.InkMuted) { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1, VerticalOptions = LayoutOptions.Center };
    readonly AmbientLoop _float;

    public NowPlaying()
    {
        IsVisible = false;
        _title.Wrapping();
        SemanticProperties.SetHeadingLevel(_title, SemanticHeadingLevel.Level1);
        var close = DisplayParts.IconSquare(IconKind.Chevd, 36, "Close player", () => IsOpen = false);
        var label = new TextBlock(Tokens.Text.ExLabel, Tokens.Key.InkFaint, "Now playing") { VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center };
        var head = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], Padding = new Thickness(Tokens.Space.S12, Tokens.Space.S8) };
        head.Add(close, 0);
        head.Add(label, 1);

        var upNextLabel = new TextBlock(Tokens.Text.ExLabel, Tokens.Key.InkFaint, "Up next") { VerticalOptions = LayoutOptions.Center };
        var upNextRow = new HorizontalStackLayout { Spacing = Tokens.Space.S10, Children = { upNextLabel, _upNext } };
        var upNext = new Cell(upNextRow);
        upNext.Interaction = c => c.Press(upNextRow);
        upNext.Clicked += (_, _) => QueueClicked?.Invoke(this, EventArgs.Empty);

        var body = new VerticalStackLayout
        {
            Spacing = Tokens.Space.S16,
            Padding = new Thickness(Tokens.Space.S22, Tokens.Space.S8, Tokens.Space.S22, Tokens.Space.S32),
            MaximumWidthRequest = 520,
            Children =
            {
                _art,
                new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { _code, _title, _artist } },
                Scrubber, Transport, Volume, Output, Box.HRule(), upNext,
            },
        };
        _sheet.RowDefinitions = [new(GridLength.Auto), new(GridLength.Star)];
        _sheet.Add(new Box(Tokens.Key.Bg), 0, 0);
        Grid.SetRowSpan(_sheet.Children[0] as View, 2);
        _sheet.Add(head, 0, 0);
        _sheet.Add(new ScrollView { Content = body }, 0, 1);

        var swipe = new SwipeGestureRecognizer { Direction = SwipeDirection.Down };
        swipe.Swiped += (_, _) => IsOpen = false;
        head.GestureRecognizers.Add(swipe);

        _float = new AmbientLoop(this, "se-float", s =>
            _art.TranslationY = 7 * Math.Sin(2 * Math.PI * s * 1000 / Tokens.Dur.Float));

        Content = _sheet;
        SizeChanged += (_, _) => Refresh();
        Ready();
    }

    void Animate(bool open)
    {
        var reduced = Motion.Reduced;
        var travel = Math.Max(Height, 600) * 1.03;
        if (open)
        {
            IsVisible = true;
            _sheet.Opacity = reduced ? 0 : 1;
            _sheet.TranslationY = reduced ? 0 : travel;
            _art.Scale = reduced ? 1 : .9;
            Motion.Run(_sheet, "se-np", 0, 1, reduced ? 200 : Tokens.Dur.NowPlaying, Tokens.Ease.Standard, v =>
            {
                if (reduced) _sheet.Opacity = v;
                else _sheet.TranslationY = (1 - v) * travel;
            }, extremo: true, keepUnderReducedMotion: true, finished: () =>
            {
                _float.IsWanted = IsPlaying;
                Opened?.Invoke(this, EventArgs.Empty);
            });
            Motion.Run(_art, "se-np-art", .9, 1, Tokens.Loop.NowPlayingArt, Tokens.Ease.Entrance, v => _art.Scale = v, extremo: true);
        }
        else
        {
            _float.IsWanted = false;
            _art.TranslationY = 0;
            Motion.Run(_sheet, "se-np", 0, 1, reduced ? 200 : Tokens.Dur.SheetClose, Tokens.Ease.Standard, v =>
            {
                if (reduced) _sheet.Opacity = 1 - v;
                else _sheet.TranslationY = v * travel;
            }, extremo: true, keepUnderReducedMotion: true, finished: () =>
            {
                IsVisible = false;
                Closed?.Invoke(this, EventArgs.Empty);
            });
        }
    }

    protected override void Restyle()
    {
        var size = Width > 0 ? Math.Min(Width - 2 * Tokens.Space.S22, 360) : 320;
        _art.WidthRequest = Math.Max(160, size);
        _art.Source = Source;
        _art.TintId = Code ?? Title;
        _art.Code = Code;
        _art.Numeral = Numeral;
        _code.Text = string.Join(" · ", new[] { Code, Album }.Where(s => !string.IsNullOrEmpty(s)));
        _title.Text = Title;
        _artist.Text = Artist;
        _upNext.Text = UpNext;
        Transport.IsPlaying = IsPlaying;
        _float.IsWanted = IsOpen && IsPlaying && !this.AnimationIsRunning("se-np");
        if (!_float.IsRunning) _art.TranslationY = 0;
    }
}
