// Depends on: Controls/Kit.cs.
namespace StudioEli;

public enum SkeletonShape
{
    /// <summary>One text line, 10 tall.</summary>
    Line,
    /// <summary>A block that fills the space it is given: cards, tiles, chart plots.</summary>
    Block,
    /// <summary>A square of the given height: avatars and thumbnails.</summary>
    Square,
}

/// <summary>
/// Skeleton holds the place of content that is loading (K27): an elevated shape with a 1.2 s shimmer.
/// Static under reduced motion and while the window is hidden. Announced once as loading.
/// </summary>
public class Skeleton : ThemedView
{
    public static readonly BindableProperty ShapeProperty = Prop<Skeleton, SkeletonShape>(nameof(Shape), SkeletonShape.Block);

    public SkeletonShape Shape { get => (SkeletonShape)GetValue(ShapeProperty); set => SetValue(ShapeProperty, value); }

    readonly Canvas _canvas = new();
    readonly AmbientLoop _loop;
    double _phase;

    public Skeleton()
    {
        _loop = new AmbientLoop(this, "se-shimmer", s =>
        {
            _phase = s * 1000 / Tokens.Loop.Shimmer % 1;
            _canvas.Invalidate();
        });
        _canvas.Paint = (canvas, rect, p) =>
        {
            canvas.FillColor = p.Elevated;
            canvas.FillRectangle(rect);
            if (!_loop.IsRunning) return;
            // A flat band of ink at 5 percent crosses the shape once per cycle; no gradient.
            var band = rect.Width * .3f;
            var x = rect.Left - band + (float)_phase * (rect.Width + band);
            canvas.ClipRectangle(rect);
            canvas.FillColor = p.Ink.WithAlpha(.05f);
            canvas.FillRectangle(x, rect.Top, band, rect.Height);
        };
        Content = _canvas;
        SemanticProperties.SetDescription(this, "Loading");
        Ready();
        _loop.IsWanted = true;
    }

    protected override void Restyle()
    {
        switch (Shape)
        {
            case SkeletonShape.Line:
                _canvas.HeightRequest = 10;
                _canvas.WidthRequest = -1;
                break;
            case SkeletonShape.Square:
                _canvas.WidthRequest = _canvas.HeightRequest = HeightRequest > 0 ? HeightRequest : 40;
                _canvas.HorizontalOptions = LayoutOptions.Start;
                break;
            default:
                _canvas.HeightRequest = _canvas.WidthRequest = -1;
                break;
        }
        _canvas.Invalidate();
    }
}
