// Depends on: Controls/Forms.cs (BareEntry), Controls/Inputs/Symbol.cs, Controls/Forms/IFormValueControl.cs
using System.Globalization;

namespace StudioEli;

/// <summary>
/// NumericEntry edits a number inline (C-04): a minus cell, the value in Mono, a unit, and a plus cell, in one
/// framed row with rule dividers. Typed text is parsed on blur or return and clamped to Minimum..Maximum.
/// The touch keyboard is the numeric one.
/// </summary>
public class NumericEntry : ThemedView, IFormValueControl
{
    public static readonly BindableProperty ValueProperty = Prop<NumericEntry, double>(nameof(Value), 0d, BindingMode.TwoWay,
        changed: (n, _, v) =>
        {
            n.ValueChanged?.Invoke(n, v);
            n.FormValueChanged?.Invoke(n, EventArgs.Empty);
        });
    public static readonly BindableProperty MinimumProperty = Prop<NumericEntry, double>(nameof(Minimum), double.MinValue);
    public static readonly BindableProperty MaximumProperty = Prop<NumericEntry, double>(nameof(Maximum), double.MaxValue);
    public static readonly BindableProperty StepProperty = Prop<NumericEntry, double>(nameof(Step), 1d);
    public static readonly BindableProperty DecimalsProperty = Prop<NumericEntry, int>(nameof(Decimals), 0);
    public static readonly BindableProperty UnitProperty = Prop<NumericEntry, string?>(nameof(Unit), null);
    public static readonly BindableProperty LabelProperty = Prop<NumericEntry, string>(nameof(Label), "");
    public static readonly BindableProperty IsInvalidProperty = Prop<NumericEntry, bool>(nameof(IsInvalid), false);
    public static readonly BindableProperty DensityProperty = Prop<NumericEntry, Density>(nameof(Density), Density.Comfortable);

    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Minimum { get => (double)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public double Step { get => (double)GetValue(StepProperty); set => SetValue(StepProperty, value); }
    /// <summary>Digits after the decimal point, shown and kept.</summary>
    public int Decimals { get => (int)GetValue(DecimalsProperty); set => SetValue(DecimalsProperty, value); }
    /// <summary>A unit after the number in ink-muted, such as BPM or %.</summary>
    public string? Unit { get => (string?)GetValue(UnitProperty); set => SetValue(UnitProperty, value); }
    /// <summary>The spoken name. Pair with a Field-style label or a FormField for a visible one.</summary>
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public bool IsInvalid { get => (bool)GetValue(IsInvalidProperty); set => SetValue(IsInvalidProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }

    public event EventHandler<double>? ValueChanged;
    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    readonly Panel _frame = new();
    readonly BareEntry _entry = new() { FontFamily = Fonts.MonoRegular, Keyboard = Keyboard.Numeric, HorizontalTextAlignment = TextAlignment.End, VerticalTextAlignment = TextAlignment.Center };
    readonly TextBlock _unit = new(Tokens.Text.Label, Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.Center };
    readonly Cell _minus, _plus;
    readonly Symbol _minusMark = new(SymbolKind.Minus, 12), _plusMark = new(SymbolKind.Plus, 12);

    static NumericEntry() => BareEntry.Configure();

    public NumericEntry()
    {
        _minus = new Cell(_minusMark);
        _plus = new Cell(_plusMark);
        _minus.Clicked += (_, _) => Nudge(-1);
        _plus.Clicked += (_, _) => Nudge(1);
        SemanticProperties.SetDescription(_minus, "Decrease");
        SemanticProperties.SetDescription(_plus, "Increase");
        _entry.Unfocused += (_, _) =>
        {
            Commit();
            Refresh();
            FormBlurred?.Invoke(this, EventArgs.Empty);
        };
        _entry.Focused += (_, _) => Refresh();
        _entry.Completed += (_, _) => Commit();

        var grid = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)] };
        var minusRule = Box.VRule();
        minusRule.HorizontalOptions = LayoutOptions.End;
        var plusRule = Box.VRule();
        plusRule.HorizontalOptions = LayoutOptions.Start;
        grid.Add(new Grid { Children = { _minus, minusRule } }, 0);
        grid.Add(_entry, 1);
        grid.Add(_unit, 2);
        grid.Add(new Grid { Children = { _plus, plusRule } }, 3);
        _frame.Content = grid;
        Content = _frame;
        HorizontalOptions = LayoutOptions.Start;
        Ready();
    }

    object? IFormValueControl.FormValue { get => Value; set => Value = value is IConvertible c ? c.ToDouble(CultureInfo.InvariantCulture) : 0; }

    public bool FocusControl() => _entry.Focus();

    double Clamp(double v) => Math.Round(Math.Clamp(v, Minimum, Math.Max(Minimum, Maximum)), Math.Clamp(Decimals, 0, 15));

    void Nudge(int direction)
    {
        Commit();
        Value = Clamp(Value + direction * Step);
    }

    void Commit()
    {
        var text = _entry.Text?.Trim() ?? "";
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var v)) Value = Clamp(v);
        _entry.Text = Format(Value);
    }

    string Format(double v) => v.ToString("F" + Math.Clamp(Decimals, 0, 15), CultureInfo.CurrentCulture);

    protected override void Restyle()
    {
        var p = Palette;
        var height = Density == Density.Compact ? Tokens.Dens.ControlCompact : p.IsExtremo ? Tokens.Sizes.Button : Tokens.Dens.ControlComfortable;
        var cell = Platform.IsTouch ? Tokens.Sizes.Touch : height;
        _frame.HeightRequest = height;
        _minus.WidthRequest = _plus.WidthRequest = cell;
        var focused = _entry.IsFocused;
        if (!focused) _entry.Text = Format(Value);
        _entry.FontSize = p.IsExtremo ? Tokens.Text.ExBody.Size + 1 : Tokens.Text.Body.Size;
        _entry.TextColor = p[IsEnabled ? Tokens.Key.Ink : Tokens.Key.InkFaint];
        _entry.IsEnabled = IsEnabled;
        _entry.MinimumWidthRequest = 56;
        _entry.Margin = new Thickness(Tokens.Space.S12, 0, string.IsNullOrEmpty(Unit) ? Tokens.Space.S12 : Tokens.Space.S6, 0);
        _unit.Text = Unit;
        _unit.IsVisible = !string.IsNullOrEmpty(Unit);
        _unit.Margin = new Thickness(0, 0, Tokens.Space.S12, 0);
        _unit.Type = Tokens.Trait.FieldLabel(p);

        _minus.IsEnabled = IsEnabled && Value > Minimum;
        _plus.IsEnabled = IsEnabled && Value < Maximum;
        _minusMark.Ink = _minus.IsEnabled ? Tokens.Key.Ink : Tokens.Key.InkFaint;
        _plusMark.Ink = _plus.IsEnabled ? Tokens.Key.Ink : Tokens.Key.InkFaint;

        var weight = focused ? 2 : Tokens.Stroke.Hairline;
        _frame.StrokeThickness = weight;
        _frame.Padding = new Thickness(2 - weight);
        _frame.FillInk = p.IsExtremo && IsEnabled ? Tokens.Key.Surface : null;
        _frame.StrokeInk = !IsEnabled ? Tokens.Key.Rule : IsInvalid ? Tokens.Trait.ErrorBorder(p) : focused ? Tokens.Key.AccentText : Tokens.Key.Line;

        SemanticProperties.SetDescription(_entry, string.IsNullOrEmpty(Unit) ? Label : $"{Label}, {Unit}");
    }
}
