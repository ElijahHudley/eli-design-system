// Depends on: Controls/DateTime/Ticker.cs, Controls/DateTime/DateParts.cs
using System.Globalization;
using System.Windows.Input;

namespace StudioEli;

/// <summary>
/// Countdown runs a duration down to zero (05b §4): MM:SS numerals, a 2 px bar that shrinks from full to empty,
/// and a label. At 10 s and below the numerals turn accent-text. Announces at 10, 5 and 0 seconds. The bar
/// keeps moving under reduced motion: it is information, not decoration.
/// </summary>
public class Countdown : ThemedView
{
    public static readonly BindableProperty DurationProperty = Prop<Countdown, TimeSpan>(nameof(Duration), TimeSpan.FromMinutes(1),
        changed: (c, _, _) => c.Reset());
    public static readonly BindableProperty IsRunningProperty = Prop<Countdown, bool>(nameof(IsRunning), false, BindingMode.TwoWay,
        changed: (c, _, n) => c.Run(n));
    public static readonly BindableProperty CompletedCommandProperty = Prop<Countdown, ICommand?>(nameof(CompletedCommand), null);
    public static readonly BindableProperty LabelProperty = Prop<Countdown, string?>(nameof(Label), null);
    public static readonly BindableProperty SizeProperty = Prop<Countdown, double>(nameof(Size), 26d);

    public TimeSpan Duration { get => (TimeSpan)GetValue(DurationProperty); set => SetValue(DurationProperty, value); }
    /// <summary>Start and pause. Set back to false when the countdown reaches zero.</summary>
    public bool IsRunning { get => (bool)GetValue(IsRunningProperty); set => SetValue(IsRunningProperty, value); }
    public ICommand? CompletedCommand { get => (ICommand?)GetValue(CompletedCommandProperty); set => SetValue(CompletedCommandProperty, value); }
    public string? Label { get => (string?)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    TimeProvider _time = TimeProvider.System;

    /// <summary>Source of timestamps. Tests pass a fake provider.</summary>
    public TimeProvider TimeProvider
    {
        get => _time;
        set
        {
            _time = value;
            Reset();
        }
    }

    public event EventHandler? Completed;

    /// <summary>Time left.</summary>
    public TimeSpan Remaining => IsRunning && _startedAt is { } start
        ? Max0(_left - _time.GetElapsedTime(start))
        : _left;

    readonly TextBlock _minutes = new(DateStyle.Numerals(26));
    readonly TextBlock _colon = new(DateStyle.Numerals(26), Tokens.Key.Ink, ":");
    readonly TextBlock _seconds = new(DateStyle.Numerals(26));
    readonly Box _track = new(Tokens.Key.RuleFaint) { HeightRequest = 2 };
    readonly Box _bar = new(Tokens.Key.AccentText) { HeightRequest = 2, HorizontalOptions = LayoutOptions.Start, AnchorX = 0 };
    readonly TextBlock _label = new(Tokens.Text.Meta, Tokens.Key.InkMuted);
    readonly Ticker _ticker;
    TimeSpan _left;
    long? _startedAt;
    int _lastAnnounced = int.MaxValue;

    public Countdown()
    {
        _left = Duration;
        var digits = new HorizontalStackLayout { Children = { _minutes, _colon, _seconds } };
        foreach (var d in digits.Children.OfType<View>()) AutomationProperties.SetIsInAccessibleTree(d, false);
        var bar = new Grid { Children = { _track, _bar } };
        AutomationProperties.SetIsInAccessibleTree(bar, false);
        AutomationProperties.SetIsInAccessibleTree(_label, false);
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { digits, bar, _label } };
        HorizontalOptions = LayoutOptions.Start;
        // The bar is redrawn often enough to move smoothly; the digits change only on whole seconds.
        _ticker = new Ticker(this, () => TimeSpan.FromMilliseconds(100), Tick) { IsEnabled = false };
        SizeChanged += (_, _) => Refresh();
        Ready();
    }

    static TimeSpan Max0(TimeSpan t) => t < TimeSpan.Zero ? TimeSpan.Zero : t;

    /// <summary>Back to the full duration, stopped.</summary>
    public void Reset()
    {
        _startedAt = null;
        _left = Duration;
        _lastAnnounced = int.MaxValue;
        if (IsRunning) IsRunning = false;
        else Refresh();
    }

    void Run(bool running)
    {
        if (running)
        {
            if (_left <= TimeSpan.Zero) _left = Duration;
            _startedAt = _time.GetTimestamp();
        }
        else if (_startedAt is { } start)
        {
            _left = Max0(_left - _time.GetElapsedTime(start));
            _startedAt = null;
        }
        _ticker.IsEnabled = running;
        Refresh();
    }

    void Tick()
    {
        var left = Remaining;
        var whole = (int)Math.Ceiling(left.TotalSeconds);
        if (whole is 10 or 5 or 0 && whole < _lastAnnounced)
        {
            _lastAnnounced = whole;
            SemanticScreenReader.Default.Announce(whole == 0 ? $"{Label ?? "Countdown"} done" : $"{whole} seconds");
        }
        if (left <= TimeSpan.Zero && IsRunning)
        {
            _left = TimeSpan.Zero;
            _startedAt = null;
            IsRunning = false;
            Completed?.Invoke(this, EventArgs.Empty);
            if (CompletedCommand?.CanExecute(null) == true) CompletedCommand.Execute(null);
        }
        Refresh();
    }

    protected override void Restyle()
    {
        var p = Palette;
        var left = Remaining;
        var whole = (int)Math.Ceiling(left.TotalSeconds);
        var size = Math.Max(26, Size);
        var type = DateStyle.Numerals(size);
        var urgent = whole <= 10 && Duration.TotalSeconds > 0;
        var ink = urgent ? Tokens.Key.AccentText : Tokens.Key.Ink;
        _minutes.Text = (whole / 60).ToString("00", CultureInfo.InvariantCulture);
        _seconds.Text = (whole % 60).ToString("00", CultureInfo.InvariantCulture);
        foreach (var t in new[] { _minutes, _colon, _seconds })
        {
            t.Type = type;
            t.Ink = ink;
        }
        _minutes.WidthRequest = _seconds.WidthRequest = DateStyle.DigitWidth(size) * 2;
        _minutes.HorizontalTextAlignment = _seconds.HorizontalTextAlignment = TextAlignment.Center;

        var fraction = Duration > TimeSpan.Zero ? Math.Clamp(left / Duration, 0, 1) : 0;
        _bar.WidthRequest = Math.Max(0, Width) * fraction;
        _label.IsVisible = !string.IsNullOrEmpty(Label);
        _label.Text = Label;
        _label.Type = DateStyle.Weekday(p);
        SemanticProperties.SetDescription(this, $"{Label} {whole / 60} minutes {whole % 60} seconds left".Trim());
    }
}
