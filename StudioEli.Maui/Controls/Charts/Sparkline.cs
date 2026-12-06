// Depends on: nothing beyond the foundation.
using System.Globalization;

namespace StudioEli;

public enum SparklineKind
{
    /// <summary>A 2 px accent line, square caps, miter joins.</summary>
    Line,
    /// <summary>The line over a flat accent fill at the accent-dim alpha. No gradient.</summary>
    Area,
    /// <summary>Square bars with 2 px gaps.</summary>
    Bar,
    /// <summary>Up bars above the midline in status-live, down bars below in status-error: position carries the sign.</summary>
    WinLoss,
}

/// <summary>
/// Sparkline is the compact trend (shared/08 Compact): no axes, no grid, chart-1 (accent) only. Markers (5 px squares)
/// show when there are 12 points or fewer, and the last point is always marked. The line draws in over dur-6 on first
/// show; under reduced motion it appears at once. Its spoken summary gives the count, range and last value.
/// </summary>
public class Sparkline : ThemedView
{
    public static readonly BindableProperty ValuesProperty = Prop<Sparkline, IList<double>?>(nameof(Values), null);
    public static readonly BindableProperty KindProperty = Prop<Sparkline, SparklineKind>(nameof(Kind), SparklineKind.Line);
    public static readonly BindableProperty NameProperty = Prop<Sparkline, string?>(nameof(Name), null);
    public static readonly BindableProperty FormatProperty = Prop<Sparkline, string>(nameof(Format), "0.##");

    public IList<double>? Values { get => (IList<double>?)GetValue(ValuesProperty); set => SetValue(ValuesProperty, value); }
    public SparklineKind Kind { get => (SparklineKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }
    /// <summary>What the line measures, for the spoken summary: Bookings.</summary>
    public string? Name { get => (string?)GetValue(NameProperty); set => SetValue(NameProperty, value); }
    /// <summary>Number format for the spoken summary.</summary>
    public string Format { get => (string)GetValue(FormatProperty); set => SetValue(FormatProperty, value); }

    readonly Canvas _plot = new();
    double _enter = 1;
    bool _entered;

    public Sparkline()
    {
        HeightRequest = 32;
        _plot.Paint = Draw;
        Content = _plot;
        AutomationProperties.SetIsInAccessibleTree(this, true);
        Loaded += (_, _) =>
        {
            if (_entered) return;
            _entered = true;
            Motion.Run(this, "se-spark", 0, 1, Tokens.Dur.D6, Tokens.Ease.Out, v =>
            {
                _enter = v;
                _plot.Invalidate();
            });
        };
        Ready();
    }

    void Draw(ICanvas canvas, RectF rect, Palette p)
    {
        var values = Values;
        if (values is null || values.Count == 0) return;
        var pad = Kind is SparklineKind.Line or SparklineKind.Area ? 3f : 0f;
        var plot = rect.Inflate(-pad, -pad);
        var rtl = FlowDirection == FlowDirection.RightToLeft;
        var n = values.Count;

        if (Kind is SparklineKind.Bar or SparklineKind.WinLoss)
        {
            var gap = (float)Tokens.Chart.BarGap;
            var w = Math.Max(1, (plot.Width - gap * (n - 1)) / n);
            var max = Kind == SparklineKind.WinLoss ? 1 : Math.Max(values.Max(), 0);
            var min = Kind == SparklineKind.WinLoss ? -1 : Math.Min(values.Min(), 0);
            var span = Math.Max(1e-9, max - min);
            var zero = plot.Bottom - (float)((0 - min) / span) * plot.Height;
            for (var i = 0; i < n; i++)
            {
                var v = Kind == SparklineKind.WinLoss ? Math.Sign(values[i]) : values[i];
                var x = plot.Left + (rtl ? n - 1 - i : i) * (w + gap);
                var y = plot.Bottom - (float)((v - min) / span) * plot.Height;
                var h = (zero - y) * (float)_enter;
                canvas.FillColor = Kind == SparklineKind.WinLoss ? (v >= 0 ? p.StatusLive : p.StatusError) : p.Accent;
                if (Kind == SparklineKind.Bar && i == n - 1) canvas.FillColor = p.Ink;
                canvas.FillRectangle(x, Math.Min(zero, zero - h), w, Math.Max(1, Math.Abs(h)));
            }
            return;
        }

        var lo = values.Min();
        var hi = values.Max();
        var range = Math.Max(1e-9, hi - lo);
        PointF At(int i)
        {
            var fx = n == 1 ? .5f : (float)i / (n - 1);
            if (rtl) fx = 1 - fx;
            return new PointF(plot.Left + fx * plot.Width, plot.Bottom - (float)((values[i] - lo) / range) * plot.Height);
        }

        canvas.SaveState();
        canvas.ClipRectangle(rtl ? new RectF(rect.Right - rect.Width * (float)_enter, rect.Top, rect.Width * (float)_enter, rect.Height) : new RectF(rect.Left, rect.Top, rect.Width * (float)_enter, rect.Height));
        var line = new PathF();
        line.MoveTo(At(0));
        for (var i = 1; i < n; i++) line.LineTo(At(i));

        if (Kind == SparklineKind.Area)
        {
            var area = new PathF(line);
            area.LineTo(At(n - 1).X, plot.Bottom);
            area.LineTo(At(0).X, plot.Bottom);
            area.Close();
            canvas.FillColor = p.Accent.WithAlpha(Tokens.Chart.AreaAlpha);
            canvas.FillPath(area);
        }
        canvas.StrokeColor = p.Accent;
        canvas.StrokeSize = (float)Tokens.Stroke.Indicator;
        canvas.StrokeLineCap = LineCap.Square;
        canvas.StrokeLineJoin = LineJoin.Miter;
        canvas.DrawPath(line);

        var m = (float)Tokens.Measure.ChartMarker;
        canvas.FillColor = p.Accent;
        if (n <= Tokens.Chart.MarkerMaxPoints)
            for (var i = 0; i < n; i++) canvas.FillRectangle(At(i).X - m / 2, At(i).Y - m / 2, m, m);
        var last = At(n - 1);
        canvas.FillColor = p.Ink;
        canvas.FillRectangle(last.X - m / 2, last.Y - m / 2, m, m);
        canvas.RestoreState();
    }

    protected override void Restyle()
    {
        _plot.Invalidate();
        var values = Values;
        if (values is null || values.Count == 0)
        {
            SemanticProperties.SetDescription(this, $"{Name} no data".Trim());
            return;
        }
        var c = CultureInfo.CurrentCulture;
        SemanticProperties.SetDescription(this,
            $"{Name} trend, {values.Count} points, low {values.Min().ToString(Format, c)}, high {values.Max().ToString(Format, c)}, last {values[^1].ToString(Format, c)}".Trim());
    }
}
