// Depends on: Controls/Actions.cs (TransportButton).
namespace StudioEli;

public enum RepeatMode
{
    Off,
    All,
    /// <summary>Shows the 13 px accent "1" badge on the repeat button.</summary>
    One,
}

public enum TransportSize
{
    /// <summary>Player bar: 28, 32, 40, 32, 28 with 10 between.</summary>
    Medium,
    /// <summary>Now Playing: 42, 48, 64, 48, 42 with 13 between.</summary>
    Large,
}

/// <summary>
/// Transport is the shuffle, previous, play or pause, next and repeat row (extremo C-02), built from TransportButtons.
/// Play is filled accent and pings while playing; shuffle and repeat turn accent-text when on; repeat-one adds a 13 px
/// accent badge with a 1. Each button says its state. Presentational: the consumer's player handles the events.
/// </summary>
public class Transport : ThemedView
{
    public static readonly BindableProperty IsPlayingProperty = Prop<Transport, bool>(nameof(IsPlaying), false);
    public static readonly BindableProperty IsShuffleProperty = Prop<Transport, bool>(nameof(IsShuffle), false, BindingMode.TwoWay);
    public static readonly BindableProperty RepeatProperty = Prop<Transport, RepeatMode>(nameof(Repeat), RepeatMode.Off, BindingMode.TwoWay);
    public static readonly BindableProperty SizeProperty = Prop<Transport, TransportSize>(nameof(Size), TransportSize.Large);
    public static readonly BindableProperty HasModesProperty = Prop<Transport, bool>(nameof(HasModes), true);

    public bool IsPlaying { get => (bool)GetValue(IsPlayingProperty); set => SetValue(IsPlayingProperty, value); }
    public bool IsShuffle { get => (bool)GetValue(IsShuffleProperty); set => SetValue(IsShuffleProperty, value); }
    public RepeatMode Repeat { get => (RepeatMode)GetValue(RepeatProperty); set => SetValue(RepeatProperty, value); }
    public TransportSize Size { get => (TransportSize)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    /// <summary>Shows shuffle and repeat. Off for the mini player.</summary>
    public bool HasModes { get => (bool)GetValue(HasModesProperty); set => SetValue(HasModesProperty, value); }

    public event EventHandler? PlayPauseClicked;
    public event EventHandler? PreviousClicked;
    public event EventHandler? NextClicked;
    /// <summary>Shuffle was toggled; IsShuffle already holds the new value.</summary>
    public event EventHandler? ShuffleChanged;
    /// <summary>Repeat moved Off, All, One; Repeat already holds the new value.</summary>
    public event EventHandler? RepeatChanged;

    readonly TransportButton _shuffle = new() { Icon = IconKind.Shuffle };
    readonly TransportButton _prev = new() { Icon = IconKind.Prev };
    readonly TransportButton _play = new() { IsFilled = true };
    readonly TransportButton _next = new() { Icon = IconKind.Next };
    readonly TransportButton _repeat = new() { Icon = IconKind.Repeat };
    readonly Panel _badge = new() { StrokeThickness = 0, FillInk = Tokens.Key.Accent, WidthRequest = Tokens.Measure.TransportBadge, HeightRequest = Tokens.Measure.TransportBadge, HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Start, InputTransparent = true };
    readonly HorizontalStackLayout _row = new() { HorizontalOptions = LayoutOptions.Center };
    readonly Grid _repeatBox;

    public Transport()
    {
        _badge.Content = new TextBlock(Tokens.Text.ExLabel.Tracked(0), Tokens.Key.OnAccent, "1") { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        AutomationProperties.SetIsInAccessibleTree(_badge, false);
        _repeatBox = new Grid { Children = { _repeat, _badge } };
        _play.Clicked += (_, _) => PlayPauseClicked?.Invoke(this, EventArgs.Empty);
        _prev.Clicked += (_, _) => PreviousClicked?.Invoke(this, EventArgs.Empty);
        _next.Clicked += (_, _) => NextClicked?.Invoke(this, EventArgs.Empty);
        _shuffle.Clicked += (_, _) =>
        {
            IsShuffle = !IsShuffle;
            ShuffleChanged?.Invoke(this, EventArgs.Empty);
        };
        _repeat.Clicked += (_, _) =>
        {
            Repeat = Repeat switch { RepeatMode.Off => RepeatMode.All, RepeatMode.All => RepeatMode.One, _ => RepeatMode.Off };
            RepeatChanged?.Invoke(this, EventArgs.Empty);
        };
        foreach (var view in new View[] { _shuffle, _prev, _play, _next, _repeatBox }) _row.Add(view);
        Content = _row;
        Ready();
    }

    protected override void Restyle()
    {
        var large = Size == TransportSize.Large;
        double[] sizes = large ? [42, 48, 64, 48, 42] : [28, 32, 40, 32, 28];
        _row.Spacing = large ? 13 : 10;
        _shuffle.Size = sizes[0];
        _prev.Size = sizes[1];
        _play.Size = sizes[2];
        _next.Size = sizes[3];
        _repeat.Size = sizes[4];
        _badge.Margin = new Thickness(0, -4, -4, 0);
        _play.Icon = IsPlaying ? IconKind.Pause : IconKind.Play;
        _play.IsPlaying = IsPlaying;
        _shuffle.IsActive = IsShuffle;
        _repeat.IsActive = Repeat != RepeatMode.Off;
        _badge.IsVisible = Repeat == RepeatMode.One;
        _shuffle.IsVisible = _repeatBox.IsVisible = HasModes;
        // TransportButton names itself after its icon; the state goes in the hint.
        SemanticProperties.SetHint(_shuffle, IsShuffle ? "On" : "Off");
        SemanticProperties.SetHint(_repeat, Repeat switch { RepeatMode.All => "Repeat all", RepeatMode.One => "Repeat one", _ => "Off" });
        SemanticProperties.SetHint(_prev, "Previous track");
        SemanticProperties.SetHint(_next, "Next track");
    }
}
