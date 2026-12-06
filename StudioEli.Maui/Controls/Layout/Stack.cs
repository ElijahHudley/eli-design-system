// Depends on: nothing beyond the foundation.
using Microsoft.Maui.Layouts;

namespace StudioEli;

/// <summary>Cross-axis alignment of a Stack's or Inline's children.</summary>
public enum StackAlign
{
    /// <summary>Children keep their own layout options.</summary>
    Auto,
    Start,
    Center,
    End,
    /// <summary>Children fill the cross axis.</summary>
    Stretch,
}

/// <summary>Stack is a vertical flow with a gap from the space scale (layout, NEW). Gaps, never margins.</summary>
public class Stack : VerticalStackLayout
{
    public static readonly BindableProperty GapProperty = BindableProperty.Create(
        nameof(Gap), typeof(double), typeof(Stack), Tokens.Space.S16, propertyChanged: (b, _, n) => ((Stack)b).Spacing = (double)n);
    public static readonly BindableProperty AlignProperty = BindableProperty.Create(
        nameof(Align), typeof(StackAlign), typeof(Stack), StackAlign.Auto, propertyChanged: (b, _, _) => ((Stack)b).AlignAll());

    /// <summary>Space between children: a space token such as Tokens.Space.S16.</summary>
    public double Gap { get => (double)GetValue(GapProperty); set => SetValue(GapProperty, value); }
    public StackAlign Align { get => (StackAlign)GetValue(AlignProperty); set => SetValue(AlignProperty, value); }

    public Stack()
    {
        Spacing = Gap;
        ChildAdded += (_, e) => AlignOne(e.Element as View);
    }

    public Stack(double gap, params View[] children) : this()
    {
        Gap = gap;
        foreach (var child in children) Add(child);
    }

    void AlignAll()
    {
        foreach (var child in Children) AlignOne(child as View);
    }

    void AlignOne(View? view)
    {
        if (view is null || Align == StackAlign.Auto) return;
        view.HorizontalOptions = Align switch
        {
            StackAlign.Start => LayoutOptions.Start,
            StackAlign.Center => LayoutOptions.Center,
            StackAlign.End => LayoutOptions.End,
            _ => LayoutOptions.Fill,
        };
    }
}

/// <summary>
/// Inline is a horizontal flow with a gap from the space scale (layout, NEW). It wraps onto new rows by default,
/// so chips, tokens and button rows never clip when labels grow.
/// </summary>
public class Inline : Layout
{
    public static readonly BindableProperty GapProperty = BindableProperty.Create(
        nameof(Gap), typeof(double), typeof(Inline), Tokens.Space.S12, propertyChanged: (b, _, _) => ((Inline)b).InvalidateMeasure());
    public static readonly BindableProperty RowGapProperty = BindableProperty.Create(
        nameof(RowGap), typeof(double), typeof(Inline), -1d, propertyChanged: (b, _, _) => ((Inline)b).InvalidateMeasure());
    public static readonly BindableProperty AlignProperty = BindableProperty.Create(
        nameof(Align), typeof(StackAlign), typeof(Inline), StackAlign.Center, propertyChanged: (b, _, _) => ((Inline)b).InvalidateMeasure());
    public static readonly BindableProperty WrapsProperty = BindableProperty.Create(
        nameof(Wraps), typeof(bool), typeof(Inline), true, propertyChanged: (b, _, _) => ((Inline)b).InvalidateMeasure());

    /// <summary>Space between children in a row: a space token.</summary>
    public double Gap { get => (double)GetValue(GapProperty); set => SetValue(GapProperty, value); }
    /// <summary>Space between wrapped rows, or -1 to match Gap.</summary>
    public double RowGap { get => (double)GetValue(RowGapProperty); set => SetValue(RowGapProperty, value); }
    /// <summary>Vertical alignment of children within a row.</summary>
    public StackAlign Align { get => (StackAlign)GetValue(AlignProperty); set => SetValue(AlignProperty, value); }
    /// <summary>When false, one row; children past the edge get what width is left.</summary>
    public bool Wraps { get => (bool)GetValue(WrapsProperty); set => SetValue(WrapsProperty, value); }

    public Inline() { }

    public Inline(double gap, params View[] children) : this()
    {
        Gap = gap;
        foreach (var child in children) Add(child);
    }

    protected override ILayoutManager CreateLayoutManager() => new InlineManager(this);

    sealed class InlineManager(Inline inline) : ILayoutManager
    {
        public Size Measure(double widthConstraint, double heightConstraint)
        {
            var padding = inline.Padding;
            var available = Math.Max(0, widthConstraint - padding.HorizontalThickness);
            var (w, h) = Flow(available, measure: true, Rect.Zero);
            return new Size(w + padding.HorizontalThickness, h + padding.VerticalThickness);
        }

        public Size ArrangeChildren(Rect bounds)
        {
            var padding = inline.Padding;
            var inner = new Rect(bounds.X + padding.Left, bounds.Y + padding.Top,
                Math.Max(0, bounds.Width - padding.HorizontalThickness), Math.Max(0, bounds.Height - padding.VerticalThickness));
            Flow(inner.Width, measure: false, inner);
            return bounds.Size;
        }

        (double Width, double Height) Flow(double available, bool measure, Rect origin)
        {
            var gap = inline.Gap;
            var rowGap = inline.RowGap >= 0 ? inline.RowGap : gap;
            var rtl = (inline as IView).FlowDirection == Microsoft.Maui.FlowDirection.RightToLeft;
            double x = 0, y = 0, rowHeight = 0, widest = 0;
            var row = new List<(IView View, double X, Size Size)>();

            void Commit()
            {
                if (!measure)
                {
                    foreach (var (view, vx, size) in row)
                    {
                        var vy = inline.Align switch
                        {
                            StackAlign.Start or StackAlign.Stretch => 0,
                            StackAlign.End => rowHeight - size.Height,
                            StackAlign.Center or _ => (rowHeight - size.Height) / 2,
                        };
                        var h = inline.Align == StackAlign.Stretch ? rowHeight : size.Height;
                        var left = rtl ? available - vx - size.Width : vx;
                        view.Arrange(new Rect(origin.X + left, origin.Y + y + vy, size.Width, h));
                    }
                }
                widest = Math.Max(widest, x - gap);
                y += rowHeight;
                row.Clear();
                rowHeight = 0;
                x = 0;
            }

            foreach (var view in inline)
            {
                if (view.Visibility == Visibility.Collapsed) continue;
                var room = inline.Wraps ? available : Math.Max(0, available - x);
                var size = measure ? view.Measure(room, double.PositiveInfinity) : view.DesiredSize;
                if (inline.Wraps && row.Count > 0 && x + size.Width > available + .5)
                {
                    Commit();
                    y += rowGap;
                }
                row.Add((view, x, size));
                x += size.Width + gap;
                rowHeight = Math.Max(rowHeight, size.Height);
            }
            if (row.Count > 0) Commit();
            return (Math.Min(available, widest), y);
        }
    }
}
