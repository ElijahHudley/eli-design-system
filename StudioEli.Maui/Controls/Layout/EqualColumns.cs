// Depends on: nothing beyond the foundation.
using Microsoft.Maui.Layouts;

namespace StudioEli;

/// <summary>
/// Lays children out in equal-width columns, each as wide as the widest child needs (its natural width) or wider
/// when the layout is given more room. Used by Segmented and TabBar: a star-column Grid that does not fill
/// compresses its stars and truncates labels even when there is room.
/// </summary>
sealed class EqualColumns : Layout
{
    protected override ILayoutManager CreateLayoutManager() => new Manager(this);

    sealed class Manager(EqualColumns layout) : ILayoutManager
    {
        IEnumerable<IView> Visible => layout.Where(v => v.Visibility != Visibility.Collapsed);

        public Size Measure(double widthConstraint, double heightConstraint)
        {
            var views = Visible.ToList();
            if (views.Count == 0) return Size.Zero;
            double widest = 0, tallest = 0;
            foreach (var view in views)
            {
                var size = view.Measure(double.PositiveInfinity, heightConstraint);
                widest = Math.Max(widest, size.Width);
                tallest = Math.Max(tallest, size.Height);
            }
            var width = Math.Ceiling(widest) * views.Count;
            if (double.IsFinite(widthConstraint)) width = Math.Min(width, widthConstraint);
            var column = width / views.Count;
            // Re-measure at the column width so wrapping or truncating children report their real height.
            foreach (var view in views) tallest = Math.Max(tallest, view.Measure(column, heightConstraint).Height);
            return new Size(width, tallest);
        }

        public Size ArrangeChildren(Rect bounds)
        {
            var views = Visible.ToList();
            if (views.Count == 0) return bounds.Size;
            var column = bounds.Width / views.Count;
            var rtl = (layout as IView).FlowDirection == Microsoft.Maui.FlowDirection.RightToLeft;
            for (var i = 0; i < views.Count; i++)
            {
                var slot = rtl ? views.Count - 1 - i : i;
                views[i].Arrange(new Rect(bounds.X + slot * column, bounds.Y, column, bounds.Height));
            }
            return bounds.Size;
        }
    }
}
