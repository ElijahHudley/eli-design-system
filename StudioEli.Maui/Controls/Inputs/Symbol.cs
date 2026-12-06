// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>The small interface marks the 27 Extremo icons do not cover. Drawn on a 16 grid, square caps, miter joins.</summary>
public enum SymbolKind
{
    Check,
    /// <summary>The indeterminate checkbox bar.</summary>
    Dash,
    ChevronLeft,
    ChevronRight,
    ChevronUp,
    ChevronDown,
    /// <summary>The filled ▾ of a dropdown trigger.</summary>
    Caret,
    Plus,
    Minus,
    Close,
    Calendar,
    Clock,
    Eye,
    EyeOff,
    ArrowRight,
}

/// <summary>An interface mark in a colour token. Decorative: the owning control states the name.</summary>
public class Symbol : Canvas
{
    public static readonly BindableProperty KindProperty = BindableProperty.Create(
        nameof(Kind), typeof(SymbolKind), typeof(Symbol), SymbolKind.Check, propertyChanged: (b, _, _) => ((Symbol)b).Invalidate());
    public static readonly BindableProperty SizeProperty = BindableProperty.Create(
        nameof(Size), typeof(double), typeof(Symbol), 12d, propertyChanged: (b, _, n) => ((Symbol)b).WidthRequest = ((Symbol)b).HeightRequest = (double)n);
    public static readonly BindableProperty InkProperty = BindableProperty.Create(
        nameof(Ink), typeof(string), typeof(Symbol), Tokens.Key.Ink, propertyChanged: (b, _, _) => ((Symbol)b).Invalidate());
    public static readonly BindableProperty WeightProperty = BindableProperty.Create(
        nameof(Weight), typeof(double), typeof(Symbol), 1.5, propertyChanged: (b, _, _) => ((Symbol)b).Invalidate());

    public SymbolKind Kind { get => (SymbolKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    /// <summary>Colour token of the mark.</summary>
    public string Ink { get => (string)GetValue(InkProperty); set => SetValue(InkProperty, value); }
    /// <summary>Stroke weight in points at the drawn size.</summary>
    public double Weight { get => (double)GetValue(WeightProperty); set => SetValue(WeightProperty, value); }

    public Symbol()
    {
        WidthRequest = HeightRequest = Size;
        HorizontalOptions = VerticalOptions = LayoutOptions.Center;
        AutomationProperties.SetIsInAccessibleTree(this, false);
        Paint = (canvas, rect, palette) => Draw(canvas, Kind, rect, palette[Ink], (float)Weight);
    }

    public Symbol(SymbolKind kind, double size = 12, string ink = Tokens.Key.Ink) : this()
    {
        Kind = kind;
        Size = size;
        Ink = ink;
    }

    /// <summary>Draws a mark into <paramref name="rect"/>; used by controls that paint their own canvas.</summary>
    public static void Draw(ICanvas canvas, SymbolKind kind, RectF rect, Color color, float weight)
    {
        var s = Math.Min(rect.Width, rect.Height);
        var u = s / 16f;
        var ox = rect.Left + (rect.Width - s) / 2;
        var oy = rect.Top + (rect.Height - s) / 2;
        PointF P(float x, float y) => new(ox + x * u, oy + y * u);

        canvas.SaveState();
        canvas.StrokeColor = color;
        canvas.FillColor = color;
        canvas.StrokeSize = weight;
        canvas.StrokeLineCap = LineCap.Square;
        canvas.StrokeLineJoin = LineJoin.Miter;

        void Lines(params (float X, float Y)[] points)
        {
            var path = new PathF(P(points[0].X, points[0].Y));
            for (var i = 1; i < points.Length; i++) path.LineTo(P(points[i].X, points[i].Y));
            canvas.DrawPath(path);
        }

        switch (kind)
        {
            case SymbolKind.Check:
                Lines((3, 8.5f), (6.5f, 12), (13, 4.5f));
                break;
            case SymbolKind.Dash:
                Lines((4, 8), (12, 8));
                break;
            case SymbolKind.ChevronLeft:
                Lines((10, 3), (5, 8), (10, 13));
                break;
            case SymbolKind.ChevronRight:
                Lines((6, 3), (11, 8), (6, 13));
                break;
            case SymbolKind.ChevronUp:
                Lines((3, 10), (8, 5), (13, 10));
                break;
            case SymbolKind.ChevronDown:
                Lines((3, 6), (8, 11), (13, 6));
                break;
            case SymbolKind.Caret:
                var caret = new PathF(P(4, 6));
                caret.LineTo(P(12, 6));
                caret.LineTo(P(8, 11));
                caret.Close();
                canvas.FillPath(caret);
                break;
            case SymbolKind.Plus:
                Lines((8, 3), (8, 13));
                Lines((3, 8), (13, 8));
                break;
            case SymbolKind.Minus:
                Lines((3, 8), (13, 8));
                break;
            case SymbolKind.Close:
                Lines((4, 4), (12, 12));
                Lines((12, 4), (4, 12));
                break;
            case SymbolKind.Calendar:
                canvas.DrawRectangle(new RectF(P(2.5f, 3.5f), new SizeF(11 * u, 10 * u)));
                Lines((2.5f, 6.5f), (13.5f, 6.5f));
                Lines((5.5f, 2), (5.5f, 4.5f));
                Lines((10.5f, 2), (10.5f, 4.5f));
                break;
            case SymbolKind.Clock:
                canvas.DrawRectangle(new RectF(P(2.5f, 2.5f), new SizeF(11 * u, 11 * u)));
                Lines((8, 5), (8, 8), (10.5f, 9.5f));
                break;
            case SymbolKind.Eye or SymbolKind.EyeOff:
                Lines((1.5f, 8), (5, 4.5f), (11, 4.5f), (14.5f, 8), (11, 11.5f), (5, 11.5f), (1.5f, 8));
                canvas.FillRectangle(new RectF(P(6.5f, 6.5f), new SizeF(3 * u, 3 * u)));
                if (kind == SymbolKind.EyeOff) Lines((2.5f, 13.5f), (13.5f, 2.5f));
                break;
            case SymbolKind.ArrowRight:
                Lines((2, 8), (13, 8));
                Lines((9, 4), (13, 8), (9, 12));
                break;
        }
        canvas.RestoreState();
    }
}
