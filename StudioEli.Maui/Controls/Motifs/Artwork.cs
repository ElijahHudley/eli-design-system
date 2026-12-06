// Depends on: Controls/Kit.cs.
namespace StudioEli;

/// <summary>
/// ArtworkStack is the M-02 artwork stack: stage, the image, the 135 degree tint pair hashed from the entity id,
/// the 3 px dither, the ghost numeral, the corner wedge and the entity code. Decorative: hidden from assistive
/// technology; the tile that holds it is read by title. The wedge is hot in Extremo and ink elsewhere (shared/02).
/// </summary>
public class ArtworkStack : ThemedView
{
    public static readonly BindableProperty SourceProperty = Prop<ArtworkStack, ImageSource?>(nameof(Source), null);
    public static readonly BindableProperty TintIdProperty = Prop<ArtworkStack, string?>(nameof(TintId), null);
    public static readonly BindableProperty HasTintProperty = Prop<ArtworkStack, bool>(nameof(HasTint), true);
    public static readonly BindableProperty HasDitherProperty = Prop<ArtworkStack, bool>(nameof(HasDither), true);
    public static readonly BindableProperty NumeralProperty = Prop<ArtworkStack, string?>(nameof(Numeral), null);
    public static readonly BindableProperty NumeralSizeProperty = Prop<ArtworkStack, double>(nameof(NumeralSize), 64d);
    public static readonly BindableProperty HasWedgeProperty = Prop<ArtworkStack, bool>(nameof(HasWedge), true);
    public static readonly BindableProperty WedgeSizeProperty = Prop<ArtworkStack, double>(nameof(WedgeSize), Tokens.Motif.Wedge);
    public static readonly BindableProperty CodeProperty = Prop<ArtworkStack, string?>(nameof(Code), null);
    public static readonly BindableProperty AspectRatioProperty = Prop<ArtworkStack, double>(nameof(AspectRatio), 1d);

    public ImageSource? Source { get => (ImageSource?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    /// <summary>The entity id hashed into one of the seven tint pairs. Falls back to Code.</summary>
    public string? TintId { get => (string?)GetValue(TintIdProperty); set => SetValue(TintIdProperty, value); }
    public bool HasTint { get => (bool)GetValue(HasTintProperty); set => SetValue(HasTintProperty, value); }
    public bool HasDither { get => (bool)GetValue(HasDitherProperty); set => SetValue(HasDitherProperty, value); }
    /// <summary>The ghost numeral, bottom left, at .12.</summary>
    public string? Numeral { get => (string?)GetValue(NumeralProperty); set => SetValue(NumeralProperty, value); }
    /// <summary>64 phone, 80 desktop, 72 on YouTube tiles. It keeps its size as the tile grows.</summary>
    public double NumeralSize { get => (double)GetValue(NumeralSizeProperty); set => SetValue(NumeralSizeProperty, value); }
    public bool HasWedge { get => (bool)GetValue(HasWedgeProperty); set => SetValue(HasWedgeProperty, value); }
    /// <summary>26 phone, 30 desktop and YouTube.</summary>
    public double WedgeSize { get => (double)GetValue(WedgeSizeProperty); set => SetValue(WedgeSizeProperty, value); }
    /// <summary>The entity code, top left: A-001.</summary>
    public string? Code { get => (string?)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    /// <summary>Width over height: 1 albums, 16:9 video.</summary>
    public double AspectRatio { get => (double)GetValue(AspectRatioProperty); set => SetValue(AspectRatioProperty, value); }

    readonly RatioBox _box = new();
    readonly Image _image = new() { Aspect = Aspect.AspectFill };
    readonly BoxView _tint = new() { CornerRadius = 0 };
    readonly Canvas _overlay = new();
    readonly Label _ghost = new() { FontFamily = Fonts.DisplayBold, Opacity = .12, Margin = new Thickness(6, 0, 0, -12), HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.End, LineBreakMode = LineBreakMode.NoWrap };
    readonly TextBlock _code = new(Tokens.Text.ExMeta, null) { Margin = 6, HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start };

    public ArtworkStack()
    {
        _overlay.Paint = (canvas, rect, p) =>
        {
            if (HasDither) Dither(canvas, rect, p);
            if (!HasWedge) return;
            Wedge(canvas, rect, (float)WedgeSize, p.IsExtremo ? p.Hot : p.Ink);
        };
        foreach (var layer in new View[] { new Box(Tokens.Key.Stage), _image, _tint, _overlay, _ghost, _code }) _box.Children.Add(layer);
        _box.IsClippedToBounds = true;
        Content = _box;
        DisplayParts.Decorative(this);
        Ready();
    }

    /// <summary>The M-02 dither: 1 px dots of on-art white at .55 on a 3 px pitch, the layer at .16.</summary>
    public static void Dither(ICanvas canvas, RectF rect, Palette p)
    {
        var pitch = (float)Tokens.Motif.DitherPitch;
        canvas.FillColor = p.HotOptionWhite.WithAlpha(.55f * .16f);
        for (var y = rect.Top + pitch / 2; y < rect.Bottom; y += pitch)
            for (var x = rect.Left + pitch / 2; x < rect.Right; x += pitch)
                canvas.FillRectangle(x - .5f, y - .5f, 1, 1);
    }

    /// <summary>The corner wedge: a right triangle in the top end corner.</summary>
    public static void Wedge(ICanvas canvas, RectF rect, float size, Color color)
    {
        var path = new PathF();
        path.MoveTo(rect.Right - size, rect.Top);
        path.LineTo(rect.Right, rect.Top);
        path.LineTo(rect.Right, rect.Top + size);
        path.Close();
        canvas.FillColor = color;
        canvas.FillPath(path);
    }

    protected override void Restyle()
    {
        var p = Palette;
        _box.Ratio = AspectRatio;
        _image.Source = Source;
        _tint.IsVisible = HasTint;
        if (HasTint) _tint.Background = Theme.ArtworkBrush(TintId ?? Code);
        // Ghost numerals and codes sit on the dark tint in every theme: on-art white, the hot-option white token.
        _ghost.Text = Numeral;
        _ghost.FontSize = NumeralSize;
        _ghost.TextColor = p.HotOptionWhite;
        _code.Text = Code;
        _code.IsVisible = !string.IsNullOrEmpty(Code);
        _code.TextColor = p.HotOptionWhite;
        _overlay.Invalidate();
    }
}

/// <summary>Scanlines lay 2 px on, 2 px off ink lines over a surface at 4 to 7 percent (M-07). Decorative; never on chrome.</summary>
public class Scanlines : Canvas
{
    public static readonly BindableProperty IntensityProperty = BindableProperty.Create(
        nameof(Intensity), typeof(double), typeof(Scanlines), .05, propertyChanged: (b, _, _) => ((Scanlines)b).Invalidate());

    /// <summary>.04 to .07.</summary>
    public double Intensity { get => (double)GetValue(IntensityProperty); set => SetValue(IntensityProperty, value); }

    public Scanlines()
    {
        DisplayParts.Decorative(this);
        Paint = (canvas, rect, p) =>
        {
            var pitch = (float)Tokens.Measure.ScanlinePitch;
            canvas.FillColor = p.Ink.WithAlpha((float)Math.Clamp(Intensity, .04, .07));
            for (var y = rect.Top; y < rect.Bottom; y += pitch * 2)
                canvas.FillRectangle(rect.Left, y, rect.Width, pitch);
        };
    }
}

/// <summary>ConstructionGrid draws the 39 px drafting grid in the grid token (shared/02 motif). Decorative.</summary>
public class ConstructionGrid : Canvas
{
    public static readonly BindableProperty CellProperty = BindableProperty.Create(
        nameof(Cell), typeof(double), typeof(ConstructionGrid), Tokens.Measure.ConstructionCell, propertyChanged: (b, _, _) => ((ConstructionGrid)b).Invalidate());
    public static readonly BindableProperty HasAxesProperty = BindableProperty.Create(
        nameof(HasAxes), typeof(bool), typeof(ConstructionGrid), true, propertyChanged: (b, _, _) => ((ConstructionGrid)b).Invalidate());

    public double Cell { get => (double)GetValue(CellProperty); set => SetValue(CellProperty, value); }
    /// <summary>Two centre axes in rule, over the grid.</summary>
    public bool HasAxes { get => (bool)GetValue(HasAxesProperty); set => SetValue(HasAxesProperty, value); }

    public ConstructionGrid()
    {
        DisplayParts.Decorative(this);
        Paint = (canvas, rect, p) =>
        {
            var cell = (float)Math.Max(4, Cell);
            canvas.StrokeColor = p.Grid;
            canvas.StrokeSize = 1;
            for (var x = rect.Left + .5f; x <= rect.Right; x += cell) canvas.DrawLine(x, rect.Top, x, rect.Bottom);
            for (var y = rect.Top + .5f; y <= rect.Bottom; y += cell) canvas.DrawLine(rect.Left, y, rect.Right, y);
            if (!HasAxes) return;
            canvas.StrokeColor = p.Rule;
            canvas.DrawLine(rect.Center.X, rect.Top, rect.Center.X, rect.Bottom);
            canvas.DrawLine(rect.Left, rect.Center.Y, rect.Right, rect.Center.Y);
        };
    }
}

/// <summary>
/// Grain is film grain over imagery at most 6 percent (shared/02 motif): a fixed field of 1 px specks in on-art white and bg,
/// seeded so it does not shimmer between frames. Decorative; never on chrome or text.
/// </summary>
public class Grain : Canvas
{
    public static readonly BindableProperty AmountProperty = BindableProperty.Create(
        nameof(Amount), typeof(double), typeof(Grain), .05, propertyChanged: (b, _, _) => ((Grain)b).Invalidate());

    /// <summary>Alpha of the specks, capped at .06.</summary>
    public double Amount { get => (double)GetValue(AmountProperty); set => SetValue(AmountProperty, value); }

    public Grain()
    {
        DisplayParts.Decorative(this);
        Paint = (canvas, rect, p) =>
        {
            var alpha = (float)Math.Clamp(Amount, 0, .06);
            var random = new Random(7919);
            var count = (int)(rect.Width * rect.Height / 9);
            var light = p.HotOptionWhite.WithAlpha(alpha);
            var dark = p.Bg.WithAlpha(alpha);
            for (var i = 0; i < count; i++)
            {
                canvas.FillColor = (i & 1) == 0 ? light : dark;
                canvas.FillRectangle(rect.Left + (float)random.NextDouble() * rect.Width, rect.Top + (float)random.NextDouble() * rect.Height, 1, 1);
            }
        };
    }
}

/// <summary>
/// PerspectiveGrid is the Extremo floor grid (extremo 03 §3): 44 px cells in rule at half alpha, tilted 52 to 61 to 52
/// degrees over 32 s, scaled 1.45 to 1.62, drifting two cells every 11 s and fading into the horizon. A static
/// 56 degree floor under reduced motion and while hidden. Decorative.
/// </summary>
public class PerspectiveGrid : Canvas
{
    public static readonly BindableProperty IsAnimatedProperty = BindableProperty.Create(
        nameof(IsAnimated), typeof(bool), typeof(PerspectiveGrid), true, propertyChanged: (b, _, n) => ((PerspectiveGrid)b)._loop.IsWanted = (bool)n);

    public bool IsAnimated { get => (bool)GetValue(IsAnimatedProperty); set => SetValue(IsAnimatedProperty, value); }

    readonly AmbientLoop _loop;

    public PerspectiveGrid()
    {
        DisplayParts.Decorative(this);
        _loop = new AmbientLoop(this, "se-floor", _ => Invalidate());
        Paint = Draw;
        _loop.IsWanted = IsAnimated;
    }

    void Draw(ICanvas canvas, RectF rect, Palette p)
    {
        var running = _loop.IsRunning;
        var t = running ? _loop.Seconds * 1000 : 0;
        // Tilt follows a sine between 52 and 61 degrees; the static floor sits at 56.
        var wave = (1 - Math.Cos(2 * Math.PI * t / Tokens.Dur.Tilt)) / 2;
        var tilt = running ? 52 + 9 * wave : 56;
        var scale = running ? 1.45 + .17 * wave : 1.5;
        var drift = running ? t / Tokens.Dur.Drift * 2 % 1 : 0;

        var cell = (float)(Tokens.Measure.PerspectiveCell * scale);
        var horizon = rect.Top + rect.Height * .18f;
        var floor = rect.Bottom - horizon;
        var cos = (float)Math.Cos(tilt * Math.PI / 180);
        var depth = floor / Math.Max(.2f, cos);
        var focal = rect.Height * 1.1f;
        var cx = rect.Center.X;
        var baseColor = p.Rule.WithAlpha(p.Rule.Alpha * .5f);

        canvas.SaveState();
        canvas.ClipRectangle(rect);
        canvas.StrokeSize = 1;

        // Depth lines: world z from the viewer outward, projected toward the horizon.
        for (var z = (float)(drift * cell); z < depth * 3; z += cell)
        {
            var y = horizon + floor * (focal / (focal + z * (1 - cos) * 3));
            if (y < horizon + 1) break;
            var fade = Math.Clamp((y - horizon) / (floor * .6f), 0, 1);
            canvas.StrokeColor = baseColor.WithAlpha(baseColor.Alpha * fade);
            canvas.DrawLine(rect.Left, y, rect.Right, y);
        }

        // Converging lines meet at the vanishing point on the horizon.
        var spread = rect.Width * 2;
        for (var x = cx - spread; x <= cx + spread; x += cell)
        {
            // Each line fades toward the horizon in flat steps: no gradient paint.
            var top = new PointF(cx + (x - cx) * .08f, horizon);
            const int steps = 6;
            for (var s = 0; s < steps; s++)
            {
                var a = (float)s / steps;
                var b = (float)(s + 1) / steps;
                canvas.StrokeColor = baseColor.WithAlpha(baseColor.Alpha * Math.Min(1, b * 1.6f));
                canvas.DrawLine(top.X + (x - top.X) * a, horizon + floor * a, top.X + (x - top.X) * b, horizon + floor * b);
            }
        }
        canvas.RestoreState();
    }
}
