// Depends on: Controls/Media.cs (MediaTile), Controls/Display/StarRating.cs (Flag, ColorLabel).
using System.Collections;

namespace StudioEli;

/// <summary>One item for MediaGrid and Filmstrip's default tile. Any object works with your own ItemTemplate.</summary>
public sealed record MediaItem(string? Index, ImageSource? Source = null)
{
    public double AspectRatio { get; init; } = 1;
    public int Rating { get; init; }
    public Flag Flag { get; init; }
    public ColorLabel Label { get; init; }
    public bool IsVideo { get; init; }
    public string? Title { get; init; }
}

/// <summary>
/// MediaGrid is the virtualised photo grid (P08, M40): square tiles in as many columns as fit
/// (clamp(floor((W + gap) / (min + gap)), MinColumns, MaxColumns)), 2 px seams, rows realised as they scroll, so
/// 5,000 frames cost only the visible ones. The default tile is a MediaTile bound to a MediaItem.
/// </summary>
public class MediaGrid : ThemedView
{
    public static readonly BindableProperty ItemsSourceProperty = Prop<MediaGrid, IEnumerable?>(nameof(ItemsSource), null, structure: true);
    public static readonly BindableProperty ItemTemplateProperty = Prop<MediaGrid, DataTemplate?>(nameof(ItemTemplate), null, structure: true);
    public static readonly BindableProperty MinTileWidthProperty = Prop<MediaGrid, double>(nameof(MinTileWidth), 110d);
    public static readonly BindableProperty MinColumnsProperty = Prop<MediaGrid, int>(nameof(MinColumns), 2);
    public static readonly BindableProperty MaxColumnsProperty = Prop<MediaGrid, int>(nameof(MaxColumns), 8);
    public static readonly BindableProperty GapProperty = Prop<MediaGrid, double>(nameof(Gap), Tokens.Stroke.Seam, structure: true);
    public static readonly BindableProperty HeaderProperty = Prop<MediaGrid, View?>(nameof(Header), null, structure: true);
    public static readonly BindableProperty EmptyViewProperty = Prop<MediaGrid, View?>(nameof(EmptyView), null, structure: true);

    public IEnumerable? ItemsSource { get => (IEnumerable?)GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    /// <summary>Your tile. Leave null for a MediaTile bound to MediaItem.</summary>
    public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    public double MinTileWidth { get => (double)GetValue(MinTileWidthProperty); set => SetValue(MinTileWidthProperty, value); }
    public int MinColumns { get => (int)GetValue(MinColumnsProperty); set => SetValue(MinColumnsProperty, value); }
    public int MaxColumns { get => (int)GetValue(MaxColumnsProperty); set => SetValue(MaxColumnsProperty, value); }
    public double Gap { get => (double)GetValue(GapProperty); set => SetValue(GapProperty, value); }
    /// <summary>Scrolls with the grid: a title, filter chips, a sort line.</summary>
    public View? Header { get => (View?)GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    public View? EmptyView { get => (View?)GetValue(EmptyViewProperty); set => SetValue(EmptyViewProperty, value); }

    /// <summary>A tile was pressed. The argument is its item.</summary>
    public event EventHandler<object?>? ItemClicked;

    public int Columns => _layout.Span;

    readonly CollectionView _view = new() { SelectionMode = SelectionMode.None, ItemSizingStrategy = ItemSizingStrategy.MeasureFirstItem };
    GridItemsLayout _layout = new(2, ItemsLayoutOrientation.Vertical);

    public MediaGrid()
    {
        Content = _view;
        SizeChanged += (_, _) => Restyle();
        Ready();
    }

    internal void Raise(object? item) => ItemClicked?.Invoke(this, item);

    /// <summary>Scrolls an item into view.</summary>
    public void ScrollTo(int index) => _view.ScrollTo(index, -1, ScrollToPosition.MakeVisible, animate: !Motion.Reduced);

    protected override void Rebuild()
    {
        _layout = new GridItemsLayout(Math.Max(1, _layout.Span), ItemsLayoutOrientation.Vertical) { HorizontalItemSpacing = Gap, VerticalItemSpacing = Gap };
        _view.ItemsLayout = _layout;
        _view.Header = Header;
        _view.EmptyView = EmptyView;
        _view.ItemTemplate = ItemTemplate ?? new DataTemplate(() => DefaultTile(this, square: true));
        _view.ItemsSource = ItemsSource;
    }

    /// <summary>A MediaTile bound to a MediaItem's properties.</summary>
    internal static MediaTile DefaultTile(MediaGrid? owner, bool square, Action<MediaTile>? clicked = null)
    {
        var tile = new MediaTile();
        tile.SetBinding(MediaTile.IndexProperty, nameof(MediaItem.Index));
        tile.SetBinding(MediaTile.SourceProperty, nameof(MediaItem.Source));
        tile.SetBinding(MediaTile.RatingProperty, nameof(MediaItem.Rating));
        tile.SetBinding(MediaTile.FlagProperty, nameof(MediaItem.Flag));
        tile.SetBinding(MediaTile.LabelProperty, nameof(MediaItem.Label));
        tile.SetBinding(MediaTile.IsVideoProperty, nameof(MediaItem.IsVideo));
        if (!square) tile.SetBinding(MediaTile.AspectRatioProperty, nameof(MediaItem.AspectRatio));
        else tile.AspectRatio = 1;
        tile.Clicked += (_, _) =>
        {
            owner?.Raise(tile.BindingContext);
            clicked?.Invoke(tile);
        };
        return tile;
    }

    protected override void Restyle()
    {
        if (Width <= 0) return;
        var gap = Gap;
        var columns = (int)Math.Floor((Width + gap) / (Math.Max(1, MinTileWidth) + gap));
        columns = Math.Clamp(columns, Math.Max(1, MinColumns), Math.Max(MinColumns, MaxColumns));
        if (_layout.Span != columns) _layout.Span = columns;
    }
}

/// <summary>
/// Filmstrip is the desktop strip of frames under an editor (P08, SOURCE 06: 112 tall): one row of square thumbnails
/// with 2 px seams, the current frame framed in accent, realised as it scrolls.
/// </summary>
public class Filmstrip : ThemedView
{
    public static readonly BindableProperty ItemsSourceProperty = Prop<Filmstrip, IEnumerable?>(nameof(ItemsSource), null, structure: true);
    public static readonly BindableProperty SelectedItemProperty = Prop<Filmstrip, object?>(nameof(SelectedItem), null, BindingMode.TwoWay,
        changed: (f, _, n) => f.SelectionChanged?.Invoke(f, n));

    public IEnumerable? ItemsSource { get => (IEnumerable?)GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public object? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }

    public event EventHandler<object?>? SelectionChanged;

    readonly CollectionView _view = new() { SelectionMode = SelectionMode.None, HorizontalScrollBarVisibility = ScrollBarVisibility.Never };
    readonly HashSet<MediaTile> _realised = [];

    public Filmstrip()
    {
        HeightRequest = Tokens.Measure.Filmstrip;
        Content = new Grid { Padding = new Thickness(Tokens.Space.S8), Children = { _view } };
        Ready();
    }

    protected override void Rebuild()
    {
        _view.ItemsLayout = new LinearItemsLayout(ItemsLayoutOrientation.Horizontal) { ItemSpacing = Tokens.Stroke.Seam };
        _view.ItemTemplate = new DataTemplate(() =>
        {
            var tile = MediaGrid.DefaultTile(null, square: true, t => SelectedItem = t.BindingContext);
            tile.WidthRequest = tile.HeightRequest = Tokens.Measure.Filmstrip - 2 * Tokens.Space.S8;
            tile.Loaded += (_, _) => _realised.Add(tile);
            tile.Unloaded += (_, _) => _realised.Remove(tile);
            tile.BindingContextChanged += (_, _) => tile.IsSelected = tile.BindingContext is not null && Equals(tile.BindingContext, SelectedItem);
            return tile;
        });
        _view.ItemsSource = ItemsSource;
    }

    protected override void Restyle()
    {
        foreach (var tile in _realised) tile.IsSelected = tile.BindingContext is not null && Equals(tile.BindingContext, SelectedItem);
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(SelectedItem)) Restyle();
    }
}
