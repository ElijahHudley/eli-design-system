// Depends on: nothing beyond the foundation.
using Microsoft.Maui.Layouts;

namespace StudioEli;

/// <summary>
/// LayoutGrid is the page grid (layout, NEW): 12 columns at 1024 and wider, 8 from 720, 4 below, with token gutters.
/// Children say how many of the 12 columns they span with LayoutGrid.Span; at 8 columns spans scale down, and
/// under 720 every child takes the full row. Named LayoutGrid because Grid is MAUI's.
/// </summary>
public class LayoutGrid : Layout
{
    public static readonly BindableProperty SpanProperty = BindableProperty.CreateAttached(
        "Span", typeof(int), typeof(LayoutGrid), 12, propertyChanged: (b, _, _) => ((b as Element)?.Parent as LayoutGrid)?.InvalidateMeasure());
    public static readonly BindableProperty GapProperty = BindableProperty.Create(
        nameof(Gap), typeof(double), typeof(LayoutGrid), -1d, propertyChanged: (b, _, _) => ((LayoutGrid)b).InvalidateMeasure());
    public static readonly BindableProperty RowGapProperty = BindableProperty.Create(
        nameof(RowGap), typeof(double), typeof(LayoutGrid), -1d, propertyChanged: (b, _, _) => ((LayoutGrid)b).InvalidateMeasure());

    public static int GetSpan(BindableObject view) => (int)view.GetValue(SpanProperty);
    public static void SetSpan(BindableObject view, int span) => view.SetValue(SpanProperty, Math.Clamp(span, 1, 12));

    /// <summary>Column gutter, or -1 for the breakpoint gutter: 24 wide, 16 medium, 12 narrow.</summary>
    public double Gap { get => (double)GetValue(GapProperty); set => SetValue(GapProperty, value); }
    /// <summary>Row gap, or -1 to match the column gutter.</summary>
    public double RowGap { get => (double)GetValue(RowGapProperty); set => SetValue(RowGapProperty, value); }

    /// <summary>12, 8 or 4 for a width.</summary>
    public static int ColumnsFor(double width) => width >= Tokens.Bp.Full ? 12 : width >= Tokens.Bp.Compact ? 8 : 4;

    internal double GutterFor(double width) => Gap >= 0 ? Gap : width >= Tokens.Bp.Full ? Tokens.Space.S24 : width >= Tokens.Bp.Compact ? Tokens.Space.S16 : Tokens.Space.S12;

    internal int SpanFor(IView child, int columns) => columns switch
    {
        12 => GetSpan((BindableObject)child),
        8 => Math.Clamp((int)Math.Ceiling(GetSpan((BindableObject)child) * 8 / 12.0), 1, 8),
        _ => 4,
    };

    protected override ILayoutManager CreateLayoutManager() => new FlowGridManager(this, w =>
    {
        var columns = ColumnsFor(w);
        return (columns, GutterFor(w), RowGap >= 0 ? RowGap : GutterFor(w), c => SpanFor(c, columns));
    });
}

/// <summary>
/// AutoGrid fits as many equal columns as the width allows (layout, NEW):
/// columns = clamp(floor((W + gap) / (MinItemWidth + gap)), MinColumns, MaxColumns). Tiles, cards, swatches.
/// </summary>
public class AutoGrid : Layout
{
    public static readonly BindableProperty MinItemWidthProperty = BindableProperty.Create(
        nameof(MinItemWidth), typeof(double), typeof(AutoGrid), 160d, propertyChanged: (b, _, _) => ((AutoGrid)b).InvalidateMeasure());
    public static readonly BindableProperty MinColumnsProperty = BindableProperty.Create(
        nameof(MinColumns), typeof(int), typeof(AutoGrid), 1, propertyChanged: (b, _, _) => ((AutoGrid)b).InvalidateMeasure());
    public static readonly BindableProperty MaxColumnsProperty = BindableProperty.Create(
        nameof(MaxColumns), typeof(int), typeof(AutoGrid), 12, propertyChanged: (b, _, _) => ((AutoGrid)b).InvalidateMeasure());
    public static readonly BindableProperty GapProperty = BindableProperty.Create(
        nameof(Gap), typeof(double), typeof(AutoGrid), Tokens.Space.S16, propertyChanged: (b, _, _) => ((AutoGrid)b).InvalidateMeasure());

    public double MinItemWidth { get => (double)GetValue(MinItemWidthProperty); set => SetValue(MinItemWidthProperty, value); }
    public int MinColumns { get => (int)GetValue(MinColumnsProperty); set => SetValue(MinColumnsProperty, value); }
    public int MaxColumns { get => (int)GetValue(MaxColumnsProperty); set => SetValue(MaxColumnsProperty, value); }
    /// <summary>Gap between cells in both directions, a space token.</summary>
    public double Gap { get => (double)GetValue(GapProperty); set => SetValue(GapProperty, value); }

    /// <summary>The column count for a width.</summary>
    public int ColumnsFor(double width)
    {
        var fit = (int)Math.Floor((width + Gap) / (Math.Max(1, MinItemWidth) + Gap));
        return Math.Clamp(fit, Math.Max(1, MinColumns), Math.Max(Math.Max(1, MinColumns), MaxColumns));
    }

    protected override ILayoutManager CreateLayoutManager() => new FlowGridManager(this, w => (ColumnsFor(w), Gap, Gap, _ => 1));
}

/// <summary>Places children left to right in columns, wrapping when a span does not fit; each row is as tall as its tallest child.</summary>
sealed class FlowGridManager(Layout layout, Func<double, (int Columns, double Gap, double RowGap, Func<IView, int> Span)> spec) : ILayoutManager
{
    public Size Measure(double widthConstraint, double heightConstraint)
    {
        var width = double.IsFinite(widthConstraint) ? widthConstraint : Tokens.Bp.Full;
        var padding = layout.Padding;
        var inner = Math.Max(0, width - padding.HorizontalThickness);
        var height = Flow(inner, measure: true, Rect.Zero);
        return new Size(width, height + padding.VerticalThickness);
    }

    public Size ArrangeChildren(Rect bounds)
    {
        var padding = layout.Padding;
        var inner = new Rect(bounds.X + padding.Left, bounds.Y + padding.Top,
            Math.Max(0, bounds.Width - padding.HorizontalThickness), Math.Max(0, bounds.Height - padding.VerticalThickness));
        Flow(inner.Width, measure: false, inner);
        return bounds.Size;
    }

    double Flow(double width, bool measure, Rect origin)
    {
        var (columns, gap, rowGap, span) = spec(width);
        var column = (width - gap * (columns - 1)) / columns;
        var rtl = (layout as IView).FlowDirection == Microsoft.Maui.FlowDirection.RightToLeft;
        double y = 0, rowHeight = 0;
        var col = 0;
        var row = new List<(IView View, int Col, int Span)>();

        void Commit()
        {
            if (!measure)
            {
                foreach (var (view, c, s) in row)
                {
                    var w = column * s + gap * (s - 1);
                    var x = c * (column + gap);
                    if (rtl) x = width - x - w;
                    view.Arrange(new Rect(origin.X + x, origin.Y + y, w, rowHeight));
                }
            }
            y += rowHeight;
            row.Clear();
            rowHeight = 0;
            col = 0;
        }

        foreach (var view in layout)
        {
            if (view.Visibility == Visibility.Collapsed) continue;
            var s = Math.Clamp(span(view), 1, columns);
            if (col + s > columns)
            {
                Commit();
                y += rowGap;
            }
            var w = column * s + gap * (s - 1);
            var size = measure ? view.Measure(w, double.PositiveInfinity) : view.DesiredSize;
            rowHeight = Math.Max(rowHeight, size.Height);
            row.Add((view, col, s));
            col += s;
        }
        if (row.Count > 0) Commit();
        return y;
    }
}
