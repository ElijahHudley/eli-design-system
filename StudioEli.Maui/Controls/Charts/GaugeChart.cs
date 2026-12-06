// Depends on: nothing beyond the foundation.
using System.Globalization;

namespace StudioEli;

public enum GaugeKind
{
    /// <summary>A 240 degree arc with the value in condensed display type at its centre. Round geometry as data geometry.</summary>
    Arc,
    /// <summary>A square-ended bar with tick marks at the quarters.</summary>
    Linear,
}

/// <summary>
/// GaugeChart reads one value on a scale (shared/08 Radial): an arc or a linear bar, the track in rule, the value in
/// accent (status-warn and status-error past their thresholds), the reading in text. Sweeps in over dur-6 on first show;
/// instant under reduced motion.
/// </summary>
public class GaugeChart : ThemedView
{
    public static readonly BindableProperty ValueProperty = Prop<GaugeChart, double>(nameof(Value), 0d);
    public static readonly BindableProperty MinimumProperty = Prop<GaugeChart, double>(nameof(Minimum), 0d);
    public static readonly BindableProperty MaximumProperty = Prop<GaugeChart, double>(nameof(Maximum), 100d);
    public static readonly BindableProperty WarnProperty = Prop<GaugeChart, double?>(nameof(Warn), null);
    public static readonly BindableProperty ErrorProperty = Prop<GaugeChart, double?>(nameof(Error), null);
    public static readonly BindableProperty KindProperty = Prop<GaugeChart, GaugeKind>(nameof(Kind), GaugeKind.Arc);
    public static readonly BindableProperty LabelProperty = Prop<GaugeChart, string?>(nameof(Label), null);
    public static readonly BindableProperty UnitProperty = Prop<GaugeChart, string?>(nameof(Unit), null);
    public static readonly BindableProperty FormatProperty = Prop<GaugeChart, string>(nameof(Format), "0");

    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Minimum { get => (double)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public double? Warn { get => (double?)GetValue(WarnProperty); set => SetValue(WarnProperty, value); }
    public double? Error { get => (double?)GetValue(ErrorProperty); set => SetValue(ErrorProperty, value); }
    public GaugeKind Kind { get => (GaugeKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }
    public string? Label { get => (string?)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string? Unit { get => (string?)GetValue(UnitProperty); set => SetValue(UnitProperty, value); }
    public string Format { get => (string)GetValue(FormatProperty); set => SetValue(FormatProperty, value); }

    readonly Canvas _plot = new();
    readonly TextBlock _value = new(Tokens.Text.DisplayL) { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _label = new(Tokens.Text.Label, Tokens.Key.InkMuted) { HorizontalOptions = LayoutOptions.Center };
    readonly Grid _stage = [];
    double _enter = 1;
    bool _entered;

    public GaugeChart()
    {
        _plot.Paint = Draw;
        _stage.Children.Add(_plot);
        _stage.Children.Add(_value);
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { _stage, _label } };
        AutomationProperties.SetIsInAccessibleTree(this, true);
        Loaded += (_, _) =>
        {
            if (_entered) return;
            _entered = true;
            Motion.Run(this, "se-gauge", 0, 1, Tokens.Dur.D6, Tokens.Ease.Out, v =>
            {
                _enter = v;
                _plot.Invalidate();
            });
        };
        Ready();
    }

    double Fraction => Math.Clamp((Value - Minimum) / Math.Max(1e-9, Maximum - Minimum), 0, 1);

    string Tone() => Error is { } e && Value >= e ? Tokens.Key.StatusError : Warn is { } w && Value >= w ? Tokens.Key.StatusWarn : Tokens.Key.Accent;

    void Draw(ICanvas canvas, RectF rect, Palette p)
    {
        var f = (float)(Fraction * _enter);
        if (Kind == GaugeKind.Linear)
        {
            var y = rect.Bottom - 10;
            canvas.FillColor = p.Rule;
            canvas.FillRectangle(rect.Left, y, rect.Width, 8);
            canvas.FillColor = p[Tone()];
            var rtl = FlowDirection == FlowDirection.RightToLeft;
            var w = rect.Width * f;
            canvas.FillRectangle(rtl ? rect.Right - w : rect.Left, y, w, 8);
            canvas.FillColor = p.InkFaint;
            for (var q = 0; q <= 4; q++) canvas.FillRectangle(rect.Left + rect.Width * q / 4 - .5f, y + 10, 1, 4);
            return;
        }
        var stroke = 8f;
        var size = Math.Min(rect.Width, rect.Height * 1.25f) - stroke;
        var box = new RectF(rect.Center.X - size / 2, rect.Top + stroke / 2, size, size);
        canvas.StrokeSize = stroke;
        canvas.StrokeLineCap = LineCap.Butt;
        // 240 degrees from lower left (210) clockwise to lower right (-30).
        canvas.StrokeColor = p.Rule;
        canvas.DrawArc(box, 210, -30, true, false);
        if (f <= 0) return;
        canvas.StrokeColor = p[Tone()];
        canvas.DrawArc(box, 210, 210 - 240 * f, true, false);
    }

    protected override void Restyle()
    {
        var c = CultureInfo.CurrentCulture;
        var arc = Kind == GaugeKind.Arc;
        _stage.HeightRequest = arc ? 120 : 52;
        _value.VerticalOptions = arc ? LayoutOptions.Center : LayoutOptions.Start;
        _value.Type = Palette.IsExtremo ? Tokens.Text.ExStat : arc ? Tokens.Text.DisplayL : Tokens.Text.DisplayM;
        var text = Value.ToString(Format, c) + (string.IsNullOrEmpty(Unit) ? "" : " " + Unit);
        _value.Text = text;
        _label.Text = Label;
        _label.IsVisible = !string.IsNullOrEmpty(Label);
        _plot.Invalidate();
        var tone = Tone();
        var state = tone == Tokens.Key.StatusError ? ", over limit" : tone == Tokens.Key.StatusWarn ? ", near limit" : "";
        SemanticProperties.SetDescription(this, $"{Label} {text} of {Maximum.ToString(Format, c)}{state}".Trim());
    }
}
