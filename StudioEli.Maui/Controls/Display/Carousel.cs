// Depends on: Controls/Kit.cs.
using System.Collections;

namespace StudioEli;

/// <summary>
/// Carousel is a snapping horizontal strip (K39): items snap to the start edge; previous and next squares and a
/// position code (03 / 12) over a 2 px progress bar sit under it. No dots. Autoplay is off by default and never runs
/// under reduced motion or while the window is hidden. Items are realised as they scroll.
/// </summary>
public class Carousel : ThemedView
{
    public static readonly BindableProperty ItemsSourceProperty = Prop<Carousel, IEnumerable?>(nameof(ItemsSource), null, structure: true);
    public static readonly BindableProperty ItemTemplateProperty = Prop<Carousel, DataTemplate?>(nameof(ItemTemplate), null, structure: true);
    public static readonly BindableProperty PositionProperty = Prop<Carousel, int>(nameof(Position), 0, BindingMode.TwoWay,
        changed: (c, _, n) => c.PositionChanged?.Invoke(c, n));
    public static readonly BindableProperty IsAutoPlayingProperty = Prop<Carousel, bool>(nameof(IsAutoPlaying), false,
        changed: (c, _, n) => c._loop.IsWanted = n);
    public static readonly BindableProperty IntervalProperty = Prop<Carousel, TimeSpan>(nameof(Interval), TimeSpan.FromSeconds(6));
    public static readonly BindableProperty StripHeightProperty = Prop<Carousel, double>(nameof(StripHeight), 200d);
    public static readonly BindableProperty SpacingProperty = Prop<Carousel, double>(nameof(Spacing), Tokens.Space.S12, structure: true);

    public IEnumerable? ItemsSource { get => (IEnumerable?)GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    /// <summary>The item view. Give it a width: the strip snaps item by item.</summary>
    public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    /// <summary>The index of the item at the start edge.</summary>
    public int Position { get => (int)GetValue(PositionProperty); set => SetValue(PositionProperty, value); }
    public bool IsAutoPlaying { get => (bool)GetValue(IsAutoPlayingProperty); set => SetValue(IsAutoPlayingProperty, value); }
    public TimeSpan Interval { get => (TimeSpan)GetValue(IntervalProperty); set => SetValue(IntervalProperty, value); }
    /// <summary>The strip's height. A horizontal collection cannot size itself to its items, so the strip is fixed.</summary>
    public double StripHeight { get => (double)GetValue(StripHeightProperty); set => SetValue(StripHeightProperty, value); }
    public double Spacing { get => (double)GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }

    public event EventHandler<int>? PositionChanged;

    readonly CollectionView _strip = new() { SelectionMode = SelectionMode.None, HorizontalScrollBarVisibility = ScrollBarVisibility.Never };
    readonly Cell _prev, _next;
    readonly TextBlock _code = new(Tokens.Text.Label, Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.Center };
    readonly Canvas _bar = new() { HeightRequest = Tokens.Stroke.Indicator, VerticalOptions = LayoutOptions.Center };
    readonly AmbientLoop _loop;
    readonly Grid _stripHost;
    double _lastAdvance;

    public Carousel()
    {
        _prev = DisplayParts.IconSquare(IconKind.Chevl, 32, "Previous", () => Go(Position - 1));
        _next = DisplayParts.IconSquare(IconKind.Chevl, 32, "Next", () => Go(Position + 1), rotation: 180);
        _strip.Scrolled += (_, e) =>
        {
            if (e.FirstVisibleItemIndex >= 0 && e.FirstVisibleItemIndex != Position) Position = e.FirstVisibleItemIndex;
        };
        _bar.Paint = (canvas, rect, p) =>
        {
            canvas.FillColor = p.Rule;
            canvas.FillRectangle(rect);
            var count = Count();
            if (count == 0) return;
            canvas.FillColor = p.Accent;
            var w = rect.Width * (Position + 1) / count;
            canvas.FillRectangle(FlowDirection == FlowDirection.RightToLeft ? rect.Right - w : rect.Left, rect.Top, w, rect.Height);
        };
        _loop = new AmbientLoop(this, "se-carousel", s =>
        {
            if (s - _lastAdvance < Interval.TotalSeconds) return;
            _lastAdvance = s;
            Go(Position + 1 >= Count() ? 0 : Position + 1);
        });
        var footer = new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
            ColumnSpacing = Tokens.Space.S12,
        };
        footer.Add(_code, 0);
        footer.Add(_bar, 2);
        footer.Add(new HorizontalStackLayout { Spacing = Tokens.Space.S4, Children = { _prev, _next } }, 3);
        // The strip sits in a fixed-height, clipped row: unbounded, the native collection drew its items past the
        // control's bounds and over the views below it.
        _stripHost = new Grid { IsClippedToBounds = true, Children = { _strip } };
        var root = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)], RowSpacing = Tokens.Space.S12, IsClippedToBounds = true };
        root.Add(_stripHost, 0, 0);
        root.Add(footer, 0, 1);
        Content = root;
        Ready();
    }

    int Count() => ItemsSource switch
    {
        null => 0,
        ICollection c => c.Count,
        var e => e.Cast<object>().Count(),
    };

    /// <summary>Scrolls to an item. Uses the snap animation unless motion is reduced.</summary>
    public void Go(int index)
    {
        var count = Count();
        if (count == 0) return;
        index = Math.Clamp(index, 0, count - 1);
        Position = index;
        _strip.ScrollTo(index, -1, ScrollToPosition.Start, animate: !Motion.Reduced);
    }

    protected override void Rebuild()
    {
        _strip.ItemsLayout = new LinearItemsLayout(ItemsLayoutOrientation.Horizontal)
        {
            ItemSpacing = Spacing,
            SnapPointsType = SnapPointsType.MandatorySingle,
            SnapPointsAlignment = SnapPointsAlignment.Start,
        };
        _strip.ItemTemplate = ItemTemplate;
        _strip.ItemsSource = ItemsSource;
    }

    protected override void Restyle()
    {
        _stripHost.HeightRequest = StripHeight;
        var count = Count();
        _code.Text = $"{Math.Min(Position + 1, Math.Max(count, 1)):00} / {count:00}";
        _prev.IsEnabled = Position > 0;
        _next.IsEnabled = Position < count - 1;
        _bar.Invalidate();
        SemanticProperties.SetDescription(_code, $"Item {Position + 1} of {count}");
    }
}
