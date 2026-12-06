// Depends on: Controls/DateTime/Ticker.cs, Controls/DateTime/CalendarEngine.cs (HourCycle), Controls/DateTime/DateParts.cs
using System.Globalization;

namespace StudioEli;

/// <summary>Shared time source, zone and hour cycle of the two clocks.</summary>
public abstract class ClockBase : ThemedView
{
    public static readonly BindableProperty TimeZoneProperty = Prop<ClockBase, TimeZoneInfo?>(nameof(TimeZone), null);
    public static readonly BindableProperty ShowSecondsProperty = Prop<ClockBase, bool>(nameof(ShowSeconds), true,
        changed: (c, _, _) => c.Ticks.Restart());
    public static readonly BindableProperty LabelProperty = Prop<ClockBase, string?>(nameof(Label), null);

    /// <summary>The zone shown, or null for local time.</summary>
    public TimeZoneInfo? TimeZone { get => (TimeZoneInfo?)GetValue(TimeZoneProperty); set => SetValue(TimeZoneProperty, value); }
    public bool ShowSeconds { get => (bool)GetValue(ShowSecondsProperty); set => SetValue(ShowSecondsProperty, value); }
    /// <summary>The place name in the label line: LOCAL by default, or the zone's id.</summary>
    public string? Label { get => (string?)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }

    TimeProvider _time = TimeProvider.System;

    /// <summary>Source of now. Tests pass a fake provider.</summary>
    public TimeProvider TimeProvider
    {
        get => _time;
        set
        {
            _time = value;
            Ticks.Restart();
        }
    }

    private protected readonly Ticker Ticks;

    protected ClockBase()
    {
        Ticks = new Ticker(this, () => Ticks is null ? TimeSpan.FromSeconds(1) : NextDelay(Now), Tick);
        AutomationProperties.SetIsInAccessibleTree(this, true);
    }

    /// <summary>Now in the clock's zone.</summary>
    protected DateTimeOffset Now => TimeZone is { } zone ? TimeZoneInfo.ConvertTime(_time.GetUtcNow(), zone) : _time.GetLocalNow();

    /// <summary>Under reduced motion clocks change once a minute.</summary>
    protected bool PerSecond => ShowSeconds && !Motion.Reduced;

    TimeSpan NextDelay(DateTimeOffset now) => PerSecond || SecondsMatter ? Ticker.ToNextSecond(now) : Ticker.ToNextMinute(now);

    /// <summary>True when a per-second change is drawn even under reduced motion (the digital seconds digits).</summary>
    protected virtual bool SecondsMatter => false;

    protected abstract void Tick();

    /// <summary>"LOCAL · UTC−06:00 · SAT 05 DEC".</summary>
    protected string LabelLine(DateTimeOffset now, bool withDate)
    {
        var offset = now.Offset;
        var sign = offset < TimeSpan.Zero ? "−" : "+";
        var place = Label ?? (TimeZone is null ? "LOCAL" : TimeZone.Id);
        var parts = new List<string> { place, $"UTC{sign}{Math.Abs(offset.Hours):00}:{Math.Abs(offset.Minutes):00}" };
        if (withDate) parts.Add(now.ToString("ddd dd MMM", CultureInfo.CurrentCulture));
        return string.Join(" · ", parts);
    }

    /// <summary>Spoken time, once per minute.</summary>
    protected static string Spoken(DateTimeOffset now) => now.ToString("t", CultureInfo.CurrentCulture);
}

/// <summary>
/// DigitalClock shows HH:MM(:SS) in Condensed 700 (05b §4). The colon blinks each second; it stays on under
/// reduced motion. A label line names the place, the UTC offset and the date. Not focusable.
/// </summary>
public class DigitalClock : ClockBase
{
    public static readonly BindableProperty HourCycleProperty = Prop<DigitalClock, HourCycle>(nameof(HourCycle), HourCycle.H23);
    public static readonly BindableProperty ShowDateProperty = Prop<DigitalClock, bool>(nameof(ShowDate), true);
    public static readonly BindableProperty SizeProperty = Prop<DigitalClock, double>(nameof(Size), 26d);
    public static readonly BindableProperty AnnouncesMinuteProperty = Prop<DigitalClock, bool>(nameof(AnnouncesMinute), false);

    public HourCycle HourCycle { get => (HourCycle)GetValue(HourCycleProperty); set => SetValue(HourCycleProperty, value); }
    public bool ShowDate { get => (bool)GetValue(ShowDateProperty); set => SetValue(ShowDateProperty, value); }
    /// <summary>Numeral size: display-m 26 up to display-xl.</summary>
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    /// <summary>Speaks the time when the minute changes. Off by default: a clock that talks every minute is noise unless it is the point of the screen.</summary>
    public bool AnnouncesMinute { get => (bool)GetValue(AnnouncesMinuteProperty); set => SetValue(AnnouncesMinuteProperty, value); }

    readonly TextBlock[] _groups = [new(DateStyle.Numerals(26)), new(DateStyle.Numerals(26)), new(DateStyle.Numerals(26))];
    readonly TextBlock[] _colons = [new(DateStyle.Numerals(26), Tokens.Key.Ink, ":"), new(DateStyle.Numerals(26), Tokens.Key.Ink, ":")];
    readonly TextBlock _period = new(Tokens.Text.Label, Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.End };
    readonly TextBlock _label = new(Tokens.Text.Meta, Tokens.Key.InkMuted);
    int _lastMinute = -1;
    DateTimeOffset _now;

    public DigitalClock()
    {
        var row = new HorizontalStackLayout { Spacing = 0, Children = { _groups[0], _colons[0], _groups[1], _colons[1], _groups[2], _period } };
        _period.Margin = new Thickness(Tokens.Space.S6, 0, 0, 4);
        foreach (var part in row.Children.OfType<View>()) AutomationProperties.SetIsInAccessibleTree(part, false);
        AutomationProperties.SetIsInAccessibleTree(_label, false);
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S4, Children = { row, _label } };
        HorizontalOptions = LayoutOptions.Start;
        _now = Now;
        Ready();
    }

    protected override bool SecondsMatter => ShowSeconds;

    protected override void Tick()
    {
        _now = Now;
        if (_now.Minute != _lastMinute)
        {
            if (_lastMinute >= 0 && AnnouncesMinute) SemanticScreenReader.Default.Announce(Spoken(_now));
            _lastMinute = _now.Minute;
        }
        Refresh();
    }

    protected override void Restyle()
    {
        var p = Palette;
        var now = _now;
        var twelve = HourCycle == HourCycle.H12 || (HourCycle == HourCycle.Auto && CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains('h'));
        var hour = twelve ? DateSegments.To12(now.Hour).Hour : now.Hour;
        var size = Math.Max(26, Size);
        var type = DateStyle.Numerals(size);
        var digit = DateStyle.DigitWidth(size);

        string[] texts = [hour.ToString("00", CultureInfo.InvariantCulture), now.Minute.ToString("00", CultureInfo.InvariantCulture), now.Second.ToString("00", CultureInfo.InvariantCulture)];
        for (var i = 0; i < 3; i++)
        {
            _groups[i].Type = type;
            _groups[i].Text = texts[i];
            _groups[i].Ink = Tokens.Key.Ink;
            // Fixed-width digit cells: the numerals do not shift as they change.
            _groups[i].WidthRequest = digit * 2;
            _groups[i].HorizontalTextAlignment = TextAlignment.Center;
        }
        _groups[2].IsVisible = _colons[1].IsVisible = ShowSeconds;
        var blinkOff = PerSecond && now.Second % 2 == 1;
        foreach (var colon in _colons)
        {
            colon.Type = type;
            colon.Ink = Tokens.Key.Ink;
            colon.Opacity = blinkOff ? .25 : 1;
        }
        _period.IsVisible = twelve;
        _period.Text = now.Hour < 12 ? "AM" : "PM";
        _period.Type = p.IsExtremo ? Tokens.Text.ExLabel : Tokens.Text.Label;
        _label.Type = DateStyle.Weekday(p);
        _label.Text = LabelLine(now, ShowDate);
        SemanticProperties.SetDescription(this, $"{Spoken(now)}, {LabelLine(now, ShowDate)}");
    }
}

public enum ClockNumerals
{
    None,
    /// <summary>12, 3, 6 and 9 in Mono 10.</summary>
    Quarters,
}

/// <summary>
/// AnalogClock has a square face (05b §4): a 1 px line frame with 12 ticks on the square's edge, quarter ticks
/// 2 px. Hour hand 2 px ink at 50 %, minute 1 px ink at 78 %, second 1 px accent-text at 86 %; all tick
/// discretely. A 4 px ink pivot. Under reduced motion the second hand is hidden and the hands move per minute.
/// </summary>
public class AnalogClock : ClockBase
{
    public static readonly BindableProperty NumeralsProperty = Prop<AnalogClock, ClockNumerals>(nameof(Numerals), ClockNumerals.None);
    public static readonly BindableProperty SizeProperty = Prop<AnalogClock, double>(nameof(Size), 160d);
    public static readonly BindableProperty ShowLabelProperty = Prop<AnalogClock, bool>(nameof(ShowLabel), false);

    public ClockNumerals Numerals { get => (ClockNumerals)GetValue(NumeralsProperty); set => SetValue(NumeralsProperty, value); }
    /// <summary>Side of the square face.</summary>
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    public bool ShowLabel { get => (bool)GetValue(ShowLabelProperty); set => SetValue(ShowLabelProperty, value); }

    readonly Canvas _face;
    readonly Grid _dial = new();
    readonly TextBlock[] _numerals = [.. new[] { "12", "3", "6", "9" }.Select(t => new TextBlock(Tokens.Text.Meta.At(10), Tokens.Key.InkMuted, t))];
    readonly TextBlock _label = new(Tokens.Text.Meta, Tokens.Key.InkMuted);
    DateTimeOffset _now;
    int _lastMinute = -1;

    public AnalogClock()
    {
        _face = new Canvas(Draw);
        AutomationProperties.SetIsInAccessibleTree(_face, false);
        _dial.Add(_face);
        _numerals[0].HorizontalOptions = LayoutOptions.Center;
        _numerals[0].VerticalOptions = LayoutOptions.Start;
        _numerals[1].HorizontalOptions = LayoutOptions.End;
        _numerals[1].VerticalOptions = LayoutOptions.Center;
        _numerals[2].HorizontalOptions = LayoutOptions.Center;
        _numerals[2].VerticalOptions = LayoutOptions.End;
        _numerals[3].HorizontalOptions = LayoutOptions.Start;
        _numerals[3].VerticalOptions = LayoutOptions.Center;
        foreach (var n in _numerals)
        {
            n.InputTransparent = true;
            AutomationProperties.SetIsInAccessibleTree(n, false);
            _dial.Add(n);
        }
        AutomationProperties.SetIsInAccessibleTree(_label, false);
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { _dial, _label } };
        HorizontalOptions = LayoutOptions.Start;
        _now = Now;
        Ready();
    }

    protected override void Tick()
    {
        _now = Now;
        if (_now.Minute != _lastMinute)
        {
            _lastMinute = _now.Minute;
            Refresh();
        }
        else _face.Invalidate();
    }

    /// <summary>Where a ray from the centre at <paramref name="angle"/> (radians, 0 at 12, clockwise) meets a square of half-side <paramref name="half"/>.</summary>
    static PointF OnSquare(PointF centre, float half, double angle)
    {
        var dx = Math.Sin(angle);
        var dy = -Math.Cos(angle);
        var t = half / Math.Max(Math.Abs(dx), Math.Abs(dy));
        return new PointF(centre.X + (float)(dx * t), centre.Y + (float)(dy * t));
    }

    void Draw(ICanvas canvas, RectF rect, Palette p)
    {
        var side = Math.Min(rect.Width, rect.Height);
        var face = new RectF(rect.Center.X - side / 2, rect.Center.Y - side / 2, side, side);
        var centre = face.Center;
        var half = side / 2 - .5f;

        canvas.StrokeLineCap = LineCap.Butt;
        canvas.StrokeColor = p.Line;
        canvas.StrokeSize = (float)Tokens.Stroke.Hairline;
        canvas.DrawRectangle(face.Inflate(-.5f, -.5f));

        var numerals = Numerals == ClockNumerals.Quarters;
        for (var i = 0; i < 12; i++)
        {
            var quarter = i % 3 == 0;
            if (quarter && numerals) continue;
            var angle = i * Math.PI / 6;
            var length = quarter ? side * .09f : side * .05f;
            var outer = OnSquare(centre, half, angle);
            var inner = OnSquare(centre, half - length, angle);
            canvas.StrokeColor = quarter ? p.Ink : p.InkMuted;
            canvas.StrokeSize = quarter ? 2 : (float)Tokens.Stroke.Hairline;
            canvas.DrawLine(outer, inner);
        }

        var now = _now;
        var perSecond = PerSecond;
        // Discrete ticks: the minute hand jumps once a minute, the hour hand by whole minutes.
        var minuteAngle = now.Minute * Math.PI / 30;
        var hourAngle = (now.Hour % 12 + now.Minute / 60.0) * Math.PI / 6;
        Hand(canvas, centre, half * .50f, hourAngle, p.Ink, 2);
        Hand(canvas, centre, half * .78f, minuteAngle, p.Ink, (float)Tokens.Stroke.Hairline);
        if (perSecond) Hand(canvas, centre, half * .86f, now.Second * Math.PI / 30, p.AccentText, (float)Tokens.Stroke.Hairline);

        canvas.FillColor = p.Ink;
        canvas.FillRectangle(centre.X - 2, centre.Y - 2, 4, 4);
    }

    static void Hand(ICanvas canvas, PointF centre, float length, double angle, Color ink, float width)
    {
        canvas.StrokeColor = ink;
        canvas.StrokeSize = width;
        canvas.StrokeLineCap = LineCap.Butt;
        canvas.DrawLine(centre, new PointF(centre.X + (float)(Math.Sin(angle) * length), centre.Y - (float)(Math.Cos(angle) * length)));
    }

    protected override void Restyle()
    {
        var p = Palette;
        var size = Math.Max(64, Size);
        _dial.WidthRequest = _dial.HeightRequest = size;
        var inset = size * .09 + 4;
        foreach (var n in _numerals)
        {
            n.IsVisible = Numerals == ClockNumerals.Quarters;
            n.Type = p.IsExtremo ? Tokens.Text.ExMeta.At(10) : Tokens.Text.Meta.At(11);
            n.Margin = new Thickness(inset, inset - 4, inset, inset - 4);
        }
        _label.IsVisible = ShowLabel;
        _label.Type = DateStyle.Weekday(p);
        _label.Text = LabelLine(_now, false);
        _face.Invalidate();
        SemanticProperties.SetDescription(this, Spoken(_now));
    }
}
