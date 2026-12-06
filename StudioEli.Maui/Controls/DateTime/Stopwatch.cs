// Depends on: Controls/DateTime/Ticker.cs, Controls/DateTime/DateParts.cs, Controls/Inputs/KeyInput.cs, Controls/Actions.cs (Button)
using System.Globalization;

namespace StudioEli;

/// <summary>
/// StopwatchTimer (the handoff's Stopwatch; renamed so it does not hide System.Diagnostics.Stopwatch) measures elapsed time (05b §4): MM:SS.cc numerals, START / STOP, LAP and RESET, and a lap list of
/// "LAP 01 → 00:12.40". Elapsed time comes from timestamps, so a late frame never loses time; the display
/// refreshes every 50 ms. Keys: Space start / stop, L lap, R reset.
/// </summary>
public class StopwatchTimer : ThemedView
{
    public static readonly BindableProperty IsRunningProperty = Prop<StopwatchTimer, bool>(nameof(IsRunning), false, BindingMode.TwoWay,
        changed: (s, _, n) => s.Run(n));
    public static readonly BindableProperty SizeProperty = Prop<StopwatchTimer, double>(nameof(Size), 36d);
    public static readonly BindableProperty ShowControlsProperty = Prop<StopwatchTimer, bool>(nameof(ShowControls), true);

    public bool IsRunning { get => (bool)GetValue(IsRunningProperty); set => SetValue(IsRunningProperty, value); }
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    public bool ShowControls { get => (bool)GetValue(ShowControlsProperty); set => SetValue(ShowControlsProperty, value); }

    /// <summary>Source of timestamps. Tests pass a fake provider.</summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;

    public TimeSpan Elapsed => _banked + (_startedAt is { } s ? TimeProvider.GetElapsedTime(s) : TimeSpan.Zero);

    /// <summary>Lap split times, oldest first.</summary>
    public IReadOnlyList<TimeSpan> Laps => _laps;

    readonly TextBlock _time = new(DateStyle.Numerals(36));
    readonly Button _start = new() { Variant = ButtonVariant.Primary, Size = ButtonSize.Sm };
    readonly Button _lap = new() { Text = "LAP", Variant = ButtonVariant.Secondary, Size = ButtonSize.Sm };
    readonly Button _reset = new() { Text = "RESET", Variant = ButtonVariant.Text, Size = ButtonSize.Sm };
    readonly HorizontalStackLayout _controls = new() { Spacing = Tokens.Space.S8 };
    readonly VerticalStackLayout _lapList = new();
    readonly List<TimeSpan> _laps = [];
    readonly Ticker _ticker;
    readonly FocusRing _ring = new();
    TimeSpan _banked;
    long? _startedAt;

    public StopwatchTimer()
    {
        _start.Clicked += (_, _) => IsRunning = !IsRunning;
        _lap.Clicked += (_, _) => Lap();
        _reset.Clicked += (_, _) => Reset();
        _controls.Add(_start);
        _controls.Add(_lap);
        _controls.Add(_reset);
        AutomationProperties.SetIsInAccessibleTree(_time, false);
        var root = new Grid { Children = { new VerticalStackLayout { Spacing = Tokens.Space.S12, Children = { _time, _controls, _lapList } }, _ring } };
        Content = root;
        HorizontalOptions = LayoutOptions.Start;
        _ticker = new Ticker(this, () => TimeSpan.FromMilliseconds(50), () => RenderTime()) { IsEnabled = false };
        KeyInput.Attach(this, OnKey, focused => _ring.Update(focused && KeyInput.LastInputWasKeyboard));
        Ready();
    }

    bool OnKey(KeyPress k)
    {
        if (k.Key == KeyName.Space)
        {
            IsRunning = !IsRunning;
            return true;
        }
        switch (char.ToLowerInvariant(k.Char ?? '\0'))
        {
            case 'l':
                Lap();
                return true;
            case 'r':
                Reset();
                return true;
        }
        return false;
    }

    void Run(bool running)
    {
        if (running) _startedAt ??= TimeProvider.GetTimestamp();
        else if (_startedAt is { } s)
        {
            _banked += TimeProvider.GetElapsedTime(s);
            _startedAt = null;
        }
        _ticker.IsEnabled = running;
        SemanticScreenReader.Default.Announce(running ? "Started" : $"Stopped at {Spoken(Elapsed)}");
        Refresh();
    }

    public void Lap()
    {
        if (!IsRunning) return;
        var now = Elapsed;
        _laps.Add(now);
        SemanticScreenReader.Default.Announce($"Lap {_laps.Count}, {Spoken(now)}");
        Refresh(structure: true);
    }

    public void Reset()
    {
        if (IsRunning) IsRunning = false;
        _banked = TimeSpan.Zero;
        _startedAt = null;
        _laps.Clear();
        Refresh(structure: true);
    }

    static string Format(TimeSpan t) =>
        $"{(int)t.TotalMinutes:00}:{t.Seconds:00}.{t.Milliseconds / 10:00}";

    static string Spoken(TimeSpan t) => $"{(int)t.TotalMinutes} minutes {t.Seconds}.{t.Milliseconds / 10:00} seconds";

    void RenderTime() => _time.Text = Format(Elapsed);

    protected override void Rebuild()
    {
        _lapList.Clear();
        for (var i = _laps.Count - 1; i >= 0; i--)
        {
            var row = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = Tokens.Space.S12 };
            var name = new TextBlock(Tokens.Text.Label, Tokens.Key.InkMuted, $"LAP {i + 1:00} →");
            var time = new TextBlock(Tokens.Text.Value, Tokens.Key.Ink, Format(_laps[i])) { HorizontalTextAlignment = TextAlignment.End };
            row.Add(name, 0);
            row.Add(time, 1);
            SemanticProperties.SetDescription(row, $"Lap {i + 1}, {Spoken(_laps[i])}");
            _lapList.Add(row);
            _lapList.Add(Box.HRule());
        }
    }

    protected override void Restyle()
    {
        var p = Palette;
        var size = Math.Max(26, Size);
        _time.Type = DateStyle.Numerals(size);
        _time.Ink = Tokens.Key.Ink;
        // Fixed width: MM:SS.cc as 7 digit cells and two separators, so the numerals never shift.
        _time.WidthRequest = DateStyle.DigitWidth(size) * 6 + size * .6;
        RenderTime();
        _start.Text = IsRunning ? "STOP" : Elapsed > TimeSpan.Zero ? "RESUME" : "START";
        _lap.IsEnabled = IsRunning;
        _reset.IsEnabled = !IsRunning && Elapsed > TimeSpan.Zero;
        _controls.IsVisible = ShowControls;
        foreach (var row in _lapList.Children.OfType<Grid>())
            foreach (var t in row.Children.OfType<TextBlock>())
                t.Type = t.HorizontalTextAlignment == TextAlignment.End ? Tokens.Text.Value : p.IsExtremo ? Tokens.Text.ExLabel : Tokens.Text.Label;
        SemanticProperties.SetDescription(this, $"Stopwatch, {Spoken(Elapsed)}");
        SemanticProperties.SetHint(this, "Space starts or stops, L laps, R resets");
    }
}
