// Depends on: Controls/Motifs/Artwork.cs, Controls/Media/Transport.cs, Controls/Media/Scrubber.cs, Controls/Media/VolumeRow.cs, Controls/Media/OutputSwitch.cs, Controls/Media/Oscilloscope.cs.
namespace StudioEli;

/// <summary>
/// PlayerBar is the desktop player along the foot of the window (extremo C-05, AB-09): 76 tall on chrome over a rule.
/// The track (art, title, artist) on the start side; the medium Transport over a compact Scrubber in the middle; the
/// Oscilloscope, VolumeRow and OutputSwitch on the end. It reflows by its own width: at 1280 and up 300 | * | 300;
/// 1024 to 1279 240 | * | 240 without the scope; 720 to 1023 200 | * | 120 with volume and output folded away.
/// The parts are exposed so the consumer wires them to its player.
/// </summary>
public class PlayerBar : ThemedView
{
    public static readonly BindableProperty TitleProperty = Prop<PlayerBar, string?>(nameof(Title), null);
    public static readonly BindableProperty ArtistProperty = Prop<PlayerBar, string?>(nameof(Artist), null);
    public static readonly BindableProperty CodeProperty = Prop<PlayerBar, string?>(nameof(Code), null);
    public static readonly BindableProperty SourceProperty = Prop<PlayerBar, ImageSource?>(nameof(Source), null);
    public static readonly BindableProperty IsPlayingProperty = Prop<PlayerBar, bool>(nameof(IsPlaying), false);

    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Artist { get => (string?)GetValue(ArtistProperty); set => SetValue(ArtistProperty, value); }
    public string? Code { get => (string?)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    public ImageSource? Source { get => (ImageSource?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    /// <summary>Sets the transport, the scope and the art together.</summary>
    public bool IsPlaying { get => (bool)GetValue(IsPlayingProperty); set => SetValue(IsPlayingProperty, value); }

    public Transport Transport { get; } = new() { Size = TransportSize.Medium };
    public Scrubber Scrubber { get; } = new() { IsCompact = true };
    public VolumeRow Volume { get; } = new() { HasBoost = false };
    public OutputSwitch Output { get; } = new();
    public Oscilloscope Scope { get; } = new() { HeightRequest = 28 };

    readonly Grid _grid = new() { ColumnSpacing = Tokens.Space.S16, Padding = new Thickness(Tokens.Space.S16, Tokens.Space.S6) };
    readonly ArtworkStack _art = new() { WidthRequest = 48, HeightRequest = 48, HasDither = false, WedgeSize = 12, VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _title = new(Tokens.Text.ExRowTitle) { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    readonly TextBlock _artist = new(Tokens.Text.ExMeta.Tracked(.08), Tokens.Key.InkMuted) { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    readonly VerticalStackLayout _end;
    int _tier = -1;

    public PlayerBar()
    {
        var text = new VerticalStackLayout { Spacing = Tokens.Space.S2, VerticalOptions = LayoutOptions.Center, Children = { _title, _artist } };
        var track = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = Tokens.Space.S12 };
        track.Add(_art, 0);
        track.Add(text, 1);
        var middle = new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center, Children = { Transport, Scrubber } };
        _end = new VerticalStackLayout { Spacing = Tokens.Space.S4, VerticalOptions = LayoutOptions.Center, Children = { Scope, Volume, Output } };
        _grid.Add(track, 0);
        _grid.Add(middle, 1);
        _grid.Add(_end, 2);
        Volume.VolumeChanged += (_, v) => Scope.Volume = v;
        Content = new Grid { MinimumHeightRequest = Tokens.Sizes.Playerbar, Children = { new Box(Tokens.Key.Chrome), _grid, new Box(Tokens.Key.Rule) { HeightRequest = Tokens.Stroke.Hairline, VerticalOptions = LayoutOptions.Start } } };
        SizeChanged += (_, _) => Restyle();
        Ready();
    }

    protected override void Restyle()
    {
        // Until laid out, assume the narrowest tier so the first pass never asks for more than the container.
        var w = Width > 0 ? Width : 0;
        var tier = w >= 1280 ? 0 : w >= Tokens.Bp.Full ? 1 : 2;
        if (tier != _tier)
        {
            _tier = tier;
            double side = tier switch { 0 => 300, 1 => 240, _ => 200 };
            double end = tier == 2 ? 120 : side;
            _grid.ColumnDefinitions = [new(new GridLength(side)), new(GridLength.Star), new(new GridLength(end))];
            Scope.IsVisible = tier == 0;
            Volume.IsVisible = Output.IsVisible = tier < 2;
        }
        _art.Source = Source;
        _art.TintId = Code ?? Title;
        _title.Text = Title;
        _artist.Text = Artist;
        Transport.IsPlaying = IsPlaying;
        Scope.IsPlaying = IsPlaying;
        SemanticProperties.SetDescription(_title, string.Join(", ", new[] { Title, Artist }.Where(s => !string.IsNullOrEmpty(s))));
    }
}
