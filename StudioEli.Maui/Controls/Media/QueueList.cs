// Depends on: Controls/Media.cs (TrackRow).
using System.Collections;

namespace StudioEli;

/// <summary>One track for QueueList.</summary>
public sealed record QueueTrack(string Title, string? Subtitle = null, string? Duration = null, string? Code = null)
{
    public ImageSource? Source { get; init; }
    public string? Badge { get; init; }
}

/// <summary>
/// QueueList is the play queue (extremo C-06, AB-06): TrackRows with grips, the current track in accent-text with the
/// dancing EQ, realised as they scroll (5,000 tracks cost only the visible rows). With CanReorder and an
/// ObservableCollection source, rows drag to a new place and Reordered fires. Pressing a row raises TrackClicked.
/// </summary>
public class QueueList : ThemedView
{
    public static readonly BindableProperty ItemsSourceProperty = Prop<QueueList, IEnumerable?>(nameof(ItemsSource), null, structure: true);
    public static readonly BindableProperty CurrentItemProperty = Prop<QueueList, object?>(nameof(CurrentItem), null);
    public static readonly BindableProperty IsPlayingProperty = Prop<QueueList, bool>(nameof(IsPlaying), false);
    public static readonly BindableProperty CanReorderProperty = Prop<QueueList, bool>(nameof(CanReorder), true, structure: true);
    public static readonly BindableProperty HeaderProperty = Prop<QueueList, View?>(nameof(Header), null, structure: true);

    /// <summary>QueueTrack items. Use an ObservableCollection to reorder.</summary>
    public IEnumerable? ItemsSource { get => (IEnumerable?)GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public object? CurrentItem { get => GetValue(CurrentItemProperty); set => SetValue(CurrentItemProperty, value); }
    public bool IsPlaying { get => (bool)GetValue(IsPlayingProperty); set => SetValue(IsPlayingProperty, value); }
    public bool CanReorder { get => (bool)GetValue(CanReorderProperty); set => SetValue(CanReorderProperty, value); }
    public View? Header { get => (View?)GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }

    public event EventHandler<object?>? TrackClicked;
    public event EventHandler<object?>? MoreClicked;
    public event EventHandler? Reordered;

    readonly CollectionView _view = new() { SelectionMode = SelectionMode.None, ItemSizingStrategy = ItemSizingStrategy.MeasureFirstItem };
    readonly HashSet<TrackRow> _realised = [];

    public QueueList()
    {
        _view.ReorderCompleted += (_, _) => Reordered?.Invoke(this, EventArgs.Empty);
        Content = _view;
        Ready();
    }

    /// <summary>Scrolls the current track into view.</summary>
    public void ScrollToCurrent()
    {
        if (CurrentItem is not null) _view.ScrollTo(CurrentItem, null, ScrollToPosition.MakeVisible, animate: !Motion.Reduced);
    }

    protected override void Rebuild()
    {
        _view.Header = Header;
        _view.CanReorderItems = CanReorder;
        _view.ItemTemplate = new DataTemplate(() =>
        {
            var row = new TrackRow { HasGrip = CanReorder, HasMore = true, Padding = new Thickness(Tokens.Space.S12, 0) };
            row.SetBinding(TrackRow.TitleProperty, nameof(QueueTrack.Title));
            row.SetBinding(TrackRow.SubtitleProperty, nameof(QueueTrack.Subtitle));
            row.SetBinding(TrackRow.DurationProperty, nameof(QueueTrack.Duration));
            row.SetBinding(TrackRow.CodeProperty, nameof(QueueTrack.Code));
            row.SetBinding(TrackRow.SourceProperty, nameof(QueueTrack.Source));
            row.SetBinding(TrackRow.BadgeProperty, nameof(QueueTrack.Badge));
            row.Clicked += (_, _) => TrackClicked?.Invoke(this, row.BindingContext);
            row.MoreClicked += (_, _) => MoreClicked?.Invoke(this, row.BindingContext);
            row.BindingContextChanged += (_, _) => Mark(row);
            row.Loaded += (_, _) => _realised.Add(row);
            row.Unloaded += (_, _) => _realised.Remove(row);
            return row;
        });
        _view.ItemsSource = ItemsSource;
    }

    void Mark(TrackRow row)
    {
        var current = row.BindingContext is not null && Equals(row.BindingContext, CurrentItem);
        row.IsCurrent = current;
        row.IsPlaying = current && IsPlaying;
    }

    protected override void Restyle()
    {
        foreach (var row in _realised) Mark(row);
    }
}
