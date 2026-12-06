// Depends on: Controls/Kit.cs, Controls/Media/MediaTrack.cs.
namespace StudioEli;

/// <summary>
/// Scrubber shows and seeks the playhead (extremo C-03): elapsed time, the 2 px track with its 9 px square knob, and
/// the remaining time (−1:24). While dragging, the times follow the knob and Seeking fires; Seeked fires on release with
/// the new position. Presentational: the consumer's player owns the clock and sets Position.
/// </summary>
public class Scrubber : ThemedView
{
    public static readonly BindableProperty PositionProperty = Prop<Scrubber, TimeSpan>(nameof(Position), TimeSpan.Zero);
    public static readonly BindableProperty DurationProperty = Prop<Scrubber, TimeSpan>(nameof(Duration), TimeSpan.Zero);
    public static readonly BindableProperty ShowsRemainingProperty = Prop<Scrubber, bool>(nameof(ShowsRemaining), true);
    public static readonly BindableProperty IsCompactProperty = Prop<Scrubber, bool>(nameof(IsCompact), false, structure: true);

    public TimeSpan Position { get => (TimeSpan)GetValue(PositionProperty); set => SetValue(PositionProperty, value); }
    public TimeSpan Duration { get => (TimeSpan)GetValue(DurationProperty); set => SetValue(DurationProperty, value); }
    /// <summary>The end time counts down (−1:24) instead of showing the length.</summary>
    public bool ShowsRemaining { get => (bool)GetValue(ShowsRemainingProperty); set => SetValue(ShowsRemainingProperty, value); }
    /// <summary>Times sit beside the track (player bar) instead of under it (Now Playing).</summary>
    public bool IsCompact { get => (bool)GetValue(IsCompactProperty); set => SetValue(IsCompactProperty, value); }

    /// <summary>The knob is being dragged to this position.</summary>
    public event EventHandler<TimeSpan>? Seeking;
    /// <summary>The user let go at this position, or tapped the track.</summary>
    public event EventHandler<TimeSpan>? Seeked;

    readonly MediaTrack _track = new();
    readonly TextBlock _elapsed = new(Tokens.Text.ExMeta.Tracked(.04), Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _end = new(Tokens.Text.ExMeta.Tracked(.04), Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.Center, HorizontalTextAlignment = TextAlignment.End };
    readonly Grid _grid = [];
    TimeSpan _shown;

    public Scrubber()
    {
        _track.Moved += (fraction, released) =>
        {
            _shown = TimeSpan.FromSeconds(Duration.TotalSeconds * fraction);
            UpdateTimes();
            if (released)
            {
                Position = _shown;
                Seeked?.Invoke(this, _shown);
            }
            else Seeking?.Invoke(this, _shown);
        };
        // Timecodes keep their digit order in right-to-left layouts.
        _elapsed.FlowDirection = _end.FlowDirection = FlowDirection.LeftToRight;
        Content = _grid;
        AutomationProperties.SetIsInAccessibleTree(_track, true);
        Ready();
    }

    protected override void Rebuild()
    {
        _grid.Clear();
        _grid.RowDefinitions.Clear();
        _grid.ColumnDefinitions.Clear();
        if (IsCompact)
        {
            _grid.ColumnDefinitions = [new(new GridLength(40)), new(GridLength.Star), new(new GridLength(44))];
            _grid.ColumnSpacing = Tokens.Space.S8;
            _grid.Add(_elapsed, 0);
            _grid.Add(_track, 1);
            Grid.SetColumnSpan(_track, 1);
            _grid.Add(_end, 2);
        }
        else
        {
            _grid.ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)];
            _grid.RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)];
            _grid.Add(_track, 0, 0);
            Grid.SetColumnSpan(_track, 2);
            _grid.Add(_elapsed, 0, 1);
            _grid.Add(_end, 1, 1);
        }
    }

    void UpdateTimes()
    {
        _elapsed.Text = DisplayParts.Time(_shown);
        _end.Text = ShowsRemaining ? "−" + DisplayParts.Time(Duration - _shown) : DisplayParts.Time(Duration);
        SemanticProperties.SetDescription(_track, "Position");
        SemanticProperties.SetHint(_track, $"{DisplayParts.SpokenTime(_shown)} of {DisplayParts.SpokenTime(Duration)}");
    }

    protected override void Restyle()
    {
        _track.IsEnabled = IsEnabled && Duration > TimeSpan.Zero;
        if (!_track.IsDragging)
        {
            _shown = Position;
            _track.Value = Duration > TimeSpan.Zero ? Position.TotalSeconds / Duration.TotalSeconds : 0;
        }
        UpdateTimes();
    }
}
