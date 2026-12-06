// Depends on: nothing beyond the foundation.
using System.Globalization;

namespace StudioEli;

/// <summary>
/// Meter shows one value against its capacity (shared/08 Compact): a tracked label and the value as text over a 6 px
/// rule track filled in accent, turning status-warn past Warn and status-error past Error. The value text always carries
/// the reading, so colour is never the only signal.
/// </summary>
public class Meter : ThemedView
{
    public static readonly BindableProperty ValueProperty = Prop<Meter, double>(nameof(Value), 0d);
    public static readonly BindableProperty MaximumProperty = Prop<Meter, double>(nameof(Maximum), 1d);
    public static readonly BindableProperty WarnProperty = Prop<Meter, double?>(nameof(Warn), null);
    public static readonly BindableProperty ErrorProperty = Prop<Meter, double?>(nameof(Error), null);
    public static readonly BindableProperty LabelProperty = Prop<Meter, string?>(nameof(Label), null);
    public static readonly BindableProperty ValueTextProperty = Prop<Meter, string?>(nameof(ValueText), null);

    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    /// <summary>The value past which the fill turns status-warn.</summary>
    public double? Warn { get => (double?)GetValue(WarnProperty); set => SetValue(WarnProperty, value); }
    /// <summary>The value past which the fill turns status-error.</summary>
    public double? Error { get => (double?)GetValue(ErrorProperty); set => SetValue(ErrorProperty, value); }
    public string? Label { get => (string?)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>The reading as shown: 1.4 / 2 TB. Defaults to a percentage.</summary>
    public string? ValueText { get => (string?)GetValue(ValueTextProperty); set => SetValue(ValueTextProperty, value); }

    readonly TextBlock _label = new(Tokens.Text.Label, Tokens.Key.InkMuted);
    readonly TextBlock _value = new(Tokens.Text.Meta.Tracked(.04)) { HorizontalOptions = LayoutOptions.End };
    readonly Canvas _bar = new() { HeightRequest = 6 };

    public Meter()
    {
        var head = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)] };
        head.Add(_label, 0);
        head.Add(_value, 1);
        _bar.Paint = (canvas, rect, p) =>
        {
            canvas.FillColor = p.Rule;
            canvas.FillRectangle(rect);
            var f = (float)Math.Clamp(Value / Math.Max(1e-9, Maximum), 0, 1);
            canvas.FillColor = p[Tone()];
            var w = rect.Width * f;
            canvas.FillRectangle(FlowDirection == FlowDirection.RightToLeft ? rect.Right - w : rect.Left, rect.Top, w, rect.Height);
        };
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { head, _bar } };
        AutomationProperties.SetIsInAccessibleTree(this, true);
        Ready();
    }

    string Tone() => Error is { } e && Value >= e ? Tokens.Key.StatusError : Warn is { } w && Value >= w ? Tokens.Key.StatusWarn : Tokens.Key.Accent;

    protected override void Restyle()
    {
        var percent = Math.Round(Math.Clamp(Value / Math.Max(1e-9, Maximum), 0, 1) * 100);
        var text = ValueText ?? percent.ToString("0", CultureInfo.CurrentCulture) + "%";
        _label.Text = Label;
        _value.Text = text;
        var tone = Tone();
        _value.Ink = tone == Tokens.Key.StatusError ? Tokens.Key.StatusErrorText : tone == Tokens.Key.StatusWarn ? Tokens.Key.StatusWarnText : Tokens.Key.Ink;
        _bar.Invalidate();
        var state = tone == Tokens.Key.StatusError ? ", over limit" : tone == Tokens.Key.StatusWarn ? ", near limit" : "";
        SemanticProperties.SetDescription(this, $"{Label}, {text}{state}");
    }
}
