// Depends on: nothing beyond the foundation.
namespace StudioEli;

public enum Trend
{
    None,
    Up,
    Down,
    Flat,
}

/// <summary>
/// KpiTile states one figure (K32): a tracked label, the value in display type, a delta with its arrow and word
/// (up in status-live, down in status-error; the arrow carries the direction, not the colour), and an optional
/// chart slot under it for a Sparkline or Meter.
/// </summary>
public class KpiTile : ThemedView
{
    public static readonly BindableProperty LabelProperty = Prop<KpiTile, string?>(nameof(Label), null);
    public static readonly BindableProperty ValueProperty = Prop<KpiTile, string?>(nameof(Value), null);
    public static readonly BindableProperty UnitProperty = Prop<KpiTile, string?>(nameof(Unit), null);
    public static readonly BindableProperty DeltaProperty = Prop<KpiTile, string?>(nameof(Delta), null);
    public static readonly BindableProperty TrendProperty = Prop<KpiTile, Trend>(nameof(Trend), Trend.None);
    public static readonly BindableProperty IsUpGoodProperty = Prop<KpiTile, bool>(nameof(IsUpGood), true);
    public static readonly BindableProperty ChartProperty = Prop<KpiTile, View?>(nameof(Chart), null, structure: true);
    public static readonly BindableProperty IsFramedProperty = Prop<KpiTile, bool>(nameof(IsFramed), true);

    public string? Label { get => (string?)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string? Value { get => (string?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    /// <summary>A unit after the value: MS, GB, %.</summary>
    public string? Unit { get => (string?)GetValue(UnitProperty); set => SetValue(UnitProperty, value); }
    /// <summary>The change: +12% vs last week.</summary>
    public string? Delta { get => (string?)GetValue(DeltaProperty); set => SetValue(DeltaProperty, value); }
    public Trend Trend { get => (Trend)GetValue(TrendProperty); set => SetValue(TrendProperty, value); }
    /// <summary>Off for figures where a rise is bad (errors, latency): the colours swap, the arrows do not.</summary>
    public bool IsUpGood { get => (bool)GetValue(IsUpGoodProperty); set => SetValue(IsUpGoodProperty, value); }
    public View? Chart { get => (View?)GetValue(ChartProperty); set => SetValue(ChartProperty, value); }
    public bool IsFramed { get => (bool)GetValue(IsFramedProperty); set => SetValue(IsFramedProperty, value); }

    readonly Panel _frame = new() { Padding = Tokens.Space.S16 };
    readonly TextBlock _label = new(Tokens.Text.Label, Tokens.Key.InkMuted);
    readonly TextBlock _value = new(Tokens.Text.DisplayL);
    readonly TextBlock _unit = new(Tokens.Text.Label, Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.End };
    readonly TextBlock _delta = new(Tokens.Text.Meta);
    readonly ContentView _chart = new();

    public KpiTile()
    {
        var figure = new HorizontalStackLayout { Spacing = Tokens.Space.S6, Children = { _value, _unit } };
        _frame.Content = new VerticalStackLayout { Spacing = Tokens.Space.S8, Children = { _label, figure, _delta, _chart } };
        Content = _frame;
        AutomationProperties.SetIsInAccessibleTree(this, true);
        Ready();
    }

    protected override void Rebuild()
    {
        _chart.Content = Chart;
        _chart.IsVisible = Chart is not null;
    }

    protected override void Restyle()
    {
        var p = Palette;
        _frame.StrokeInk = IsFramed ? Tokens.Key.Line : null;
        _frame.Padding = IsFramed ? Tokens.Space.S16 : 0;
        _label.Type = p.IsExtremo ? Tokens.Text.ExLabel : Tokens.Text.Label;
        _label.Text = Label;
        _value.Type = p.IsExtremo ? Tokens.Text.ExStat.At(32) : Tokens.Text.DisplayL;
        _value.Text = Value;
        _unit.Text = Unit;
        _unit.IsVisible = !string.IsNullOrEmpty(Unit);

        var good = Trend == Trend.Up ? IsUpGood : Trend == Trend.Down ? !IsUpGood : (bool?)null;
        var arrow = Trend switch { Trend.Up => "↑ ", Trend.Down => "↓ ", Trend.Flat => "→ ", _ => "" };
        _delta.Text = arrow + Delta;
        _delta.IsVisible = !string.IsNullOrEmpty(Delta);
        _delta.Ink = good switch { true => Tokens.Key.StatusLiveText, false => Tokens.Key.StatusErrorText, _ => Tokens.Key.InkMuted };
        var word = Trend switch { Trend.Up => "up", Trend.Down => "down", Trend.Flat => "flat", _ => "" };
        SemanticProperties.SetDescription(this, $"{Label}, {Value} {Unit}, {word} {Delta}".Trim());
    }
}
