// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// AspectRatio holds its content at a width to height ratio, so media reserves its space before it loads
/// (layout, NEW). The height follows the width it is given; the content fills the box and is clipped.
/// </summary>
public class AspectRatio : ContentView
{
    public static readonly BindableProperty RatioProperty = BindableProperty.Create(
        nameof(Ratio), typeof(double), typeof(AspectRatio), 1d, propertyChanged: (b, _, _) => ((AspectRatio)b).InvalidateMeasure());

    /// <summary>Width divided by height: 1 square, 4/3 photo, 16/9 video.</summary>
    public double Ratio { get => (double)GetValue(RatioProperty); set => SetValue(RatioProperty, value); }

    public AspectRatio() => IsClippedToBounds = true;

    public AspectRatio(double ratio, View? content = null) : this()
    {
        Ratio = ratio;
        Content = content;
    }

    protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
    {
        var ratio = Ratio > 0 ? Ratio : 1;
        var width = double.IsFinite(widthConstraint) ? widthConstraint
            : WidthRequest >= 0 ? WidthRequest
            : double.IsFinite(heightConstraint) ? heightConstraint * ratio
            : base.MeasureOverride(widthConstraint, heightConstraint).Width;
        var height = width / ratio;
        base.MeasureOverride(width, height);
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Rect bounds)
    {
        base.ArrangeOverride(bounds);
        return bounds.Size;
    }
}
