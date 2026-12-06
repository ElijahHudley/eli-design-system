// Depends on: Controls/DateTime/SegmentedField.cs, Controls/DateTime/CalendarEngine.cs
namespace StudioEli;

/// <summary>
/// TimeField enters a time by segments (prefab §2): HH, MM, optional SS and AM / PM. 12 or 24 hours follow the
/// culture unless HourCycle says otherwise.
/// </summary>
public class TimeField : SegmentedField
{
    public static readonly BindableProperty ValueProperty = Prop<TimeField, TimeOnly?>(nameof(Value), null, BindingMode.TwoWay,
        changed: (f, _, n) =>
        {
            f.Reload();
            f.ValueChanged?.Invoke(f, n);
            f.RaiseValueChanged();
        });
    public static readonly BindableProperty GranularityProperty = Prop<TimeField, TimeGranularity>(nameof(Granularity), TimeGranularity.Minute, structure: true);
    public static readonly BindableProperty HourCycleProperty = Prop<TimeField, HourCycle>(nameof(HourCycle), HourCycle.Auto, structure: true);
    public static readonly BindableProperty MinuteStepProperty = Prop<TimeField, int>(nameof(MinuteStep), 1);

    /// <summary>The time, or null while the segments are empty or incomplete.</summary>
    public TimeOnly? Value { get => (TimeOnly?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public TimeGranularity Granularity { get => (TimeGranularity)GetValue(GranularityProperty); set => SetValue(GranularityProperty, value); }
    public HourCycle HourCycle { get => (HourCycle)GetValue(HourCycleProperty); set => SetValue(HourCycleProperty, value); }
    /// <summary>Minutes an arrow press moves. Any minute can still be typed.</summary>
    public int MinuteStep { get => (int)GetValue(MinuteStepProperty); set => SetValue(MinuteStepProperty, value); }

    /// <summary>Source of now, used when an empty segment is stepped.</summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;

    public event EventHandler<TimeOnly?>? ValueChanged;

    public TimeField() => Ready();

    public override object? FormValue { get => Value; set => Value = value as TimeOnly?; }

    /// <summary>True when the hour shows 1 to 12 with AM / PM.</summary>
    public bool IsTwelveHour => DateSegments.Uses12Hour(Cult, HourCycle);

    protected override IReadOnlyList<SegmentKind> Order => DateSegments.TimeOrder(Granularity, IsTwelveHour);

    protected override string Separator(SegmentKind before) =>
        Order.ToList().IndexOf(before) == Order.Count - 2 && IsTwelveHour ? " " : Cult.DateTimeFormat.TimeSeparator;

    protected override (int Min, int Max) LimitsOf(SegmentKind kind) => DateSegments.Limits(kind, IsTwelveHour);

    protected override int StepOf(SegmentKind kind) => kind == SegmentKind.Minute ? Math.Clamp(MinuteStep, 1, 30) : 1;

    protected override int StartValue(SegmentKind kind)
    {
        var now = TimeOnly.FromDateTime(TimeProvider.GetLocalNow().DateTime);
        var (h12, period) = DateSegments.To12(now.Hour);
        return kind switch
        {
            SegmentKind.Hour => IsTwelveHour ? h12 : now.Hour,
            SegmentKind.Minute => now.Minute,
            SegmentKind.Second => now.Second,
            _ => period,
        };
    }

    protected override void Load()
    {
        if (Value is not { } t)
        {
            foreach (var kind in Order) this[kind] = null;
            return;
        }
        var (h12, period) = DateSegments.To12(t.Hour);
        this[SegmentKind.Hour] = IsTwelveHour ? h12 : t.Hour;
        this[SegmentKind.Minute] = t.Minute;
        this[SegmentKind.Second] = t.Second;
        this[SegmentKind.DayPeriod] = period;
    }

    protected override void Commit()
    {
        if (!IsComplete)
        {
            Value = null;
            return;
        }
        var hour = this[SegmentKind.Hour]!.Value;
        if (IsTwelveHour) hour = DateSegments.To24(hour, this[SegmentKind.DayPeriod] ?? 0);
        var minute = Granularity >= TimeGranularity.Minute ? this[SegmentKind.Minute] ?? 0 : 0;
        var second = Granularity >= TimeGranularity.Second ? this[SegmentKind.Second] ?? 0 : 0;
        Value = new TimeOnly(hour, minute, second);
    }
}
