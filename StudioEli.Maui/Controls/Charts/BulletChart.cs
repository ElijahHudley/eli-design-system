// Depends on: nothing beyond the foundation.
using System.Globalization;

namespace StudioEli;

/// <summary>
/// BulletChart compares a measure with a target inside qualitative bands (shared/08 Compact): the bands as stepped
/// ink alphas (poor darkest), the measure as a 6 px accent bar through the middle and the target as a 2 px ink tick.
/// A label on the start side and the value on the end. Spoken as "Bookings 38 of target 45, satisfactory".
/// </summary>
public class BulletChart : ThemedView
{
    public static readonly BindableProperty ValueProperty = Prop<BulletChart, double>(nameof(Value), 0d);
    public static readonly BindableProperty TargetProperty = Prop<BulletChart, double?>(nameof(Target), null);
    public static readonly BindableProperty BandsProperty = Prop<BulletChart, IList<double>?>(nameof(Bands), null);
    public static readonly BindableProperty BandNamesProperty = Prop<BulletChart, IList<string>?>(nameof(BandNames), null);
    public static readonly BindableProperty LabelProperty = Prop<BulletChart, string?>(nameof(Label), null);
    public static readonly BindableProperty FormatProperty = Prop<BulletChart, string>(nameof(Format), "0.##");

    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double? Target { get => (double?)GetValue(TargetProperty); set => SetValue(TargetProperty, value); }
    /// <summary>Upper bounds of the qualitative bands, ascending; the last is the scale's maximum.</summary>
    public IList<double>? Bands { get => (IList<double>?)GetValue(BandsProperty); set => SetValue(BandsProperty, value); }
    /// <summary>One name per band for the spoken summary: poor, satisfactory, good.</summary>
    public IList<string>? BandNames { get => (IList<string>?)GetValue(BandNamesProperty); set => SetValue(BandNamesProperty, value); }
    public string? Label { get => (string?)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string Format { get => (string)GetValue(FormatProperty); set => SetValue(FormatProperty, value); }

    readonly TextBlock _label = new(Tokens.Text.Label, Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _value = new(Tokens.Text.Meta.Tracked(.04)) { VerticalOptions = LayoutOptions.Center, HorizontalTextAlignment = TextAlignment.End };
    readonly Canvas _plot = new() { HeightRequest = 18 };

    public BulletChart()
    {
        var grid = new Grid { ColumnDefinitions = [new(new GridLength(96)), new(GridLength.Star), new(new GridLength(56))], ColumnSpacing = Tokens.Space.S12 };
        grid.Add(_label, 0);
        grid.Add(_plot, 1);
        grid.Add(_value, 2);
        _plot.Paint = Draw;
        Content = grid;
        AutomationProperties.SetIsInAccessibleTree(this, true);
        Ready();
    }

    double Max => Math.Max(1e-9, Bands is { Count: > 0 } b ? b[^1] : Math.Max(Value, Target ?? 0));

    void Draw(ICanvas canvas, RectF rect, Palette p)
    {
        var rtl = FlowDirection == FlowDirection.RightToLeft;
        float X(double v)
        {
            var f = (float)Math.Clamp(v / Max, 0, 1);
            return rtl ? rect.Right - f * rect.Width : rect.Left + f * rect.Width;
        }
        var bands = Bands ?? [Max];
        var from = 0d;
        for (var i = 0; i < bands.Count; i++)
        {
            // Poor is darkest: alphas fall from .22 to .08 across the bands.
            var a = bands.Count == 1 ? .1f : .22f - (.14f * i / (bands.Count - 1));
            canvas.FillColor = p.Ink.WithAlpha(a);
            var x0 = X(from);
            var x1 = X(bands[i]);
            canvas.FillRectangle(Math.Min(x0, x1), rect.Top, Math.Abs(x1 - x0), rect.Height);
            from = bands[i];
        }
        var mx = X(Value);
        var start = X(0);
        canvas.FillColor = p.Accent;
        canvas.FillRectangle(Math.Min(start, mx), rect.Center.Y - 3, Math.Abs(mx - start), 6);
        if (Target is { } t)
        {
            canvas.FillColor = p.Ink;
            canvas.FillRectangle(X(t) - 1, rect.Top + 2, 2, rect.Height - 4);
        }
    }

    protected override void Restyle()
    {
        var c = CultureInfo.CurrentCulture;
        _label.Text = Label;
        _value.Text = Value.ToString(Format, c);
        _plot.Invalidate();
        var band = "";
        if (Bands is { Count: > 0 } bands && BandNames is { } names)
        {
            var i = 0;
            while (i < bands.Count - 1 && Value > bands[i]) i++;
            if (i < names.Count) band = ", " + names[i];
        }
        var target = Target is { } t ? $" of target {t.ToString(Format, c)}" : "";
        SemanticProperties.SetDescription(this, $"{Label} {Value.ToString(Format, c)}{target}{band}".Trim());
    }
}
