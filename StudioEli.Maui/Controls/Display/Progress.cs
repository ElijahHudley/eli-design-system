// Depends on: Controls/Kit.cs.
using System.Windows.Input;

namespace StudioEli;

public enum ProgressMode
{
    /// <summary>A known fraction. The fill moves linearly over 150 ms.</summary>
    Determinate,
    /// <summary>Unknown length: a 34 percent bar travels the track every 1.1 s.</summary>
    Indeterminate,
    /// <summary>The bar empties over CountdownDuration, then Completed fires (retry).</summary>
    Countdown,
}

/// <summary>
/// Progress is the 2 or 3 px bar (K30): determinate, indeterminate or countdown. It is functional motion, so the
/// indeterminate and countdown loops keep running under reduced motion; they pause while the window is hidden.
/// </summary>
public class Progress : ThemedView
{
    public static readonly BindableProperty ValueProperty = Prop<Progress, double>(nameof(Value), 0d, changed: (p, o, n) => p.Tween(o, n));
    public static readonly BindableProperty ModeProperty = Prop<Progress, ProgressMode>(nameof(Mode), ProgressMode.Determinate, changed: (p, _, _) => p.Sync(restart: true));
    public static readonly BindableProperty IsStrongProperty = Prop<Progress, bool>(nameof(IsStrong), false);
    public static readonly BindableProperty CountdownDurationProperty = Prop<Progress, TimeSpan>(nameof(CountdownDuration), TimeSpan.FromMilliseconds(Tokens.Loop.Countdown));
    public static readonly BindableProperty CompletedCommandProperty = Prop<Progress, ICommand?>(nameof(CompletedCommand), null);
    public static readonly BindableProperty LabelProperty = Prop<Progress, string?>(nameof(Label), null);
    public static readonly BindableProperty InkProperty = Prop<Progress, string>(nameof(Ink), Tokens.Key.Accent);

    /// <summary>0 to 1.</summary>
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public ProgressMode Mode { get => (ProgressMode)GetValue(ModeProperty); set => SetValue(ModeProperty, value); }
    /// <summary>3 px (indicator-strong) instead of 2.</summary>
    public bool IsStrong { get => (bool)GetValue(IsStrongProperty); set => SetValue(IsStrongProperty, value); }
    public TimeSpan CountdownDuration { get => (TimeSpan)GetValue(CountdownDurationProperty); set => SetValue(CountdownDurationProperty, value); }
    /// <summary>Runs when a countdown reaches zero.</summary>
    public ICommand? CompletedCommand { get => (ICommand?)GetValue(CompletedCommandProperty); set => SetValue(CompletedCommandProperty, value); }
    /// <summary>What is progressing, for assistive technology: Upload, Export.</summary>
    public string? Label { get => (string?)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>Fill token: accent, or a status token for a failed or finished job.</summary>
    public string Ink { get => (string)GetValue(InkProperty); set => SetValue(InkProperty, value); }

    /// <summary>A countdown reached zero.</summary>
    public event EventHandler? Completed;

    readonly Canvas _bar = new();
    readonly AmbientLoop _loop;
    double _shown, _phase;

    public Progress()
    {
        _loop = new AmbientLoop(this, "se-progress", Tick) { KeepsUnderReducedMotion = true };
        _bar.Paint = Paint;
        Content = _bar;
        VerticalOptions = LayoutOptions.Center;
        Ready();
        Sync(restart: true);
    }

    /// <summary>Starts a countdown again from full.</summary>
    public void Restart() => Sync(restart: true);

    void Tween(double from, double to)
    {
        if (Mode != ProgressMode.Determinate) return;
        Motion.Run(this, "se-progress-value", _shown, Math.Clamp(to, 0, 1), 150, Easing.Linear, v =>
        {
            _shown = v;
            _bar.Invalidate();
        }, keepUnderReducedMotion: true);
    }

    void Sync(bool restart)
    {
        if (restart) _loop.Reset();
        if (Mode == ProgressMode.Determinate) _shown = Math.Clamp(Value, 0, 1);
        _phase = Mode == ProgressMode.Countdown ? 1 : 0;
        _loop.IsWanted = Mode != ProgressMode.Determinate;
        _bar.Invalidate();
    }

    void Tick(double seconds)
    {
        if (Mode == ProgressMode.Indeterminate)
        {
            _phase = Tokens.Ease.Sweep.Ease(seconds * 1000 / Tokens.Loop.Indeterminate % 1);
        }
        else if (Mode == ProgressMode.Countdown)
        {
            var total = Math.Max(1, CountdownDuration.TotalSeconds);
            _phase = Math.Max(0, 1 - seconds / total);
            if (_phase <= 0)
            {
                _loop.IsWanted = false;
                Completed?.Invoke(this, EventArgs.Empty);
                if (CompletedCommand?.CanExecute(null) == true) CompletedCommand.Execute(null);
            }
        }
        _bar.Invalidate();
    }

    void Paint(ICanvas canvas, RectF rect, Palette p)
    {
        var h = (float)(IsStrong ? Tokens.Stroke.IndicatorStrong : Tokens.Stroke.Indicator);
        var y = rect.Center.Y - h / 2;
        canvas.FillColor = p.Rule;
        canvas.FillRectangle(rect.Left, y, rect.Width, h);
        canvas.FillColor = IsEnabled ? p[Ink] : p.InkFaint;
        var rtl = FlowDirection == FlowDirection.RightToLeft;
        switch (Mode)
        {
            case ProgressMode.Indeterminate:
                var band = rect.Width * .34f;
                var x = rect.Left - band + (float)_phase * (rect.Width + band);
                canvas.ClipRectangle(rect);
                canvas.FillRectangle(rtl ? rect.Right - (x - rect.Left) - band : x, y, band, h);
                break;
            default:
                var fraction = Mode == ProgressMode.Countdown ? (float)_phase : (float)_shown;
                var w = rect.Width * fraction;
                canvas.FillRectangle(rtl ? rect.Right - w : rect.Left, y, w, h);
                break;
        }
    }

    protected override void Restyle()
    {
        _bar.HeightRequest = IsStrong ? Tokens.Stroke.IndicatorStrong : Tokens.Stroke.Indicator;
        _bar.Invalidate();
        SemanticProperties.SetDescription(this, Label ?? "Progress");
        SemanticProperties.SetHint(this, Mode == ProgressMode.Determinate ? $"{Math.Round(Math.Clamp(Value, 0, 1) * 100)} percent" : "In progress");
    }
}

/// <summary>
/// Spinner is the inline busy mark (K30): three accent-text bars that rise and fall at 0.9, 0.8 and 1.1 s.
/// It reads as busy, so it keeps moving under reduced motion; it pauses while the window is hidden.
/// </summary>
public class Spinner : Canvas
{
    public static readonly BindableProperty IsRunningProperty = BindableProperty.Create(
        nameof(IsRunning), typeof(bool), typeof(Spinner), true, propertyChanged: (b, _, n) => ((Spinner)b).Loop.IsWanted = (bool)n);
    public static readonly BindableProperty SizeProperty = BindableProperty.Create(
        nameof(Size), typeof(double), typeof(Spinner), 12d, propertyChanged: (b, _, n) => ((Spinner)b).WidthRequest = ((Spinner)b).HeightRequest = (double)n);
    public static readonly BindableProperty InkProperty = BindableProperty.Create(
        nameof(Ink), typeof(string), typeof(Spinner), Tokens.Key.AccentText, propertyChanged: (b, _, _) => ((Spinner)b).Invalidate());

    public bool IsRunning { get => (bool)GetValue(IsRunningProperty); set => SetValue(IsRunningProperty, value); }
    /// <summary>12 inline, 16 in a status line.</summary>
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    public string Ink { get => (string)GetValue(InkProperty); set => SetValue(InkProperty, value); }

    private protected readonly AmbientLoop Loop;
    static readonly double[] Rest = [.55, 1, .7];

    public Spinner() : this(decorative: false) { }

    /// <param name="decorative">Decorative bars (the dancing EQ) stop under reduced motion and are hidden from assistive technology.</param>
    private protected Spinner(bool decorative)
    {
        WidthRequest = HeightRequest = Size;
        VerticalOptions = LayoutOptions.Center;
        HorizontalOptions = LayoutOptions.Start;
        Loop = new AmbientLoop(this, "se-bars", _ => Invalidate()) { KeepsUnderReducedMotion = !decorative };
        if (decorative) DisplayParts.Decorative(this);
        else SemanticProperties.SetDescription(this, "Busy");
        Paint = (canvas, rect, p) =>
        {
            canvas.FillColor = p[Ink];
            // Three bars two wide with a one bar gap, as the EQ is drawn (extremo 02 C-11).
            var bar = rect.Width / 5;
            var running = Loop.IsRunning;
            for (var i = 0; i < 3; i++)
            {
                var level = running
                    ? .35 + .65 * Math.Abs(Math.Sin(Math.PI * Loop.Seconds * 1000 / Tokens.Loop.Eq[i]))
                    : Rest[i];
                var h = (float)(rect.Height * level);
                canvas.FillRectangle(rect.Left + i * 2 * bar, rect.Bottom - h, bar, h);
            }
        };
        Loop.IsWanted = IsRunning;
    }
}
