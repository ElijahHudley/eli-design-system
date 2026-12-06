namespace StudioEli;

readonly record struct IconShape(PathF Path, bool Fill, float Stroke, bool Square);

static partial class IconArt
{
    static PathF Build(Action<PathF> draw)
    {
        var path = new PathF();
        draw(path);
        return path;
    }

    internal static void Draw(ICanvas canvas, IconKind kind, RectF rect, Color color)
    {
        var size = Math.Min(rect.Width, rect.Height);
        var scale = size / 18f;
        canvas.SaveState();
        canvas.Translate(rect.Left + (rect.Width - size) / 2, rect.Top + (rect.Height - size) / 2);
        canvas.Scale(scale, scale);
        canvas.FillColor = color;
        canvas.StrokeColor = color;
        canvas.StrokeLineJoin = LineJoin.Miter;
        canvas.MiterLimit = 10;
        foreach (var shape in Shapes[(int)kind])
        {
            if (shape.Fill) canvas.FillPath(shape.Path);
            if (shape.Stroke > 0)
            {
                canvas.StrokeSize = shape.Stroke;
                canvas.StrokeLineCap = shape.Square ? LineCap.Square : LineCap.Butt;
                canvas.DrawPath(shape.Path);
            }
        }
        canvas.RestoreState();
    }
}

/// <summary>One of the 27 Extremo icons, drawn from the supplied path data in a colour token. Sizes 11, 12, 15, 17, 22, 24.</summary>
public class Icon : Canvas
{
    public static readonly BindableProperty KindProperty = BindableProperty.Create(
        nameof(Kind), typeof(IconKind), typeof(Icon), IconKind.Home, propertyChanged: (b, _, _) => ((Icon)b).Invalidate());
    public static readonly BindableProperty SizeProperty = BindableProperty.Create(
        nameof(Size), typeof(double), typeof(Icon), Tokens.Sizes.IconL, propertyChanged: (b, _, n) => ((Icon)b).Resize((double)n));
    public static readonly BindableProperty InkProperty = BindableProperty.Create(
        nameof(Ink), typeof(string), typeof(Icon), Tokens.Key.Ink, propertyChanged: (b, _, _) => ((Icon)b).Invalidate());
    public static readonly BindableProperty ColorProperty = BindableProperty.Create(
        nameof(Color), typeof(Color), typeof(Icon), null, propertyChanged: (b, _, _) => ((Icon)b).Invalidate());

    public IconKind Kind { get => (IconKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    /// <summary>Colour token: ink, ink-muted or accent-text.</summary>
    public string Ink { get => (string)GetValue(InkProperty); set => SetValue(InkProperty, value); }
    /// <summary>A direct colour that wins over Ink, for icons on a fill.</summary>
    public Color? Color { get => (Color?)GetValue(ColorProperty); set => SetValue(ColorProperty, value); }

    public Icon()
    {
        Resize(Size);
        HorizontalOptions = VerticalOptions = LayoutOptions.Center;
        // Icons are decoration beside a label, or the owner states the name.
        AutomationProperties.SetIsInAccessibleTree(this, false);
        Paint = (canvas, rect, palette) => IconArt.Draw(canvas, Kind, rect, Color ?? palette[Ink]);
    }

    public Icon(IconKind kind, double size = Tokens.Sizes.IconL, string ink = Tokens.Key.Ink) : this()
    {
        Kind = kind;
        Size = size;
        Ink = ink;
    }

    void Resize(double size) => WidthRequest = HeightRequest = size;
}
