// Depends on: nothing. UI-free: no Microsoft.Maui types, so it can be unit-tested in plain .NET.
using System.Globalization;

namespace StudioEli;

/// <summary>An inclusive range of days. Start is never after End.</summary>
public readonly record struct DateRange(DateOnly Start, DateOnly End)
{
    /// <summary>The range between two days in either order.</summary>
    public static DateRange Of(DateOnly a, DateOnly b) => a <= b ? new(a, b) : new(b, a);

    public bool Contains(DateOnly date) => date >= Start && date <= End;

    /// <summary>Number of days, both ends counted.</summary>
    public int Days => End.DayNumber - Start.DayNumber + 1;
}

/// <summary>One day of a month matrix, with every flag a calendar cell needs to style and announce itself.</summary>
public readonly record struct DayCell(
    DateOnly Date,
    string DayText,
    bool IsOutsideMonth,
    bool IsToday,
    bool IsSelected,
    bool IsRangeStart,
    bool IsRangeMiddle,
    bool IsRangeEnd,
    bool IsUnavailable,
    bool IsOutOfRange,
    int EventCount,
    int WeekNumber)
{
    /// <summary>Can be chosen: inside min/max and not unavailable.</summary>
    public bool IsSelectable => !IsOutOfRange && !IsUnavailable;
}

public enum WeekNumbering
{
    /// <summary>The culture's CalendarWeekRule and first day of week.</summary>
    Culture,
    /// <summary>ISO 8601 weeks.</summary>
    Iso,
}

/// <summary>12 or 24 hour display. Auto follows the culture's short time pattern.</summary>
public enum HourCycle
{
    Auto,
    H12,
    H23,
}

/// <summary>The smallest time unit a TimeField edits.</summary>
public enum TimeGranularity
{
    Hour,
    Minute,
    Second,
}

/// <summary>A keyboard move of the calendar focus (shared/04 §1 keyboard table).</summary>
public enum CalendarMove
{
    PreviousDay,
    NextDay,
    PreviousWeek,
    NextWeek,
    WeekStart,
    WeekEnd,
    PreviousMonth,
    NextMonth,
    PreviousYear,
    NextYear,
}

/// <summary>
/// Month matrices, limits, focus moves and culture rules for the calendar family (maui/05, CalendarEngine).
/// Days are Gregorian DateOnly values; culture supplies names, first day of week and week numbering.
/// </summary>
public sealed class CalendarEngine
{
    public CultureInfo Culture { get; set; } = CultureInfo.CurrentCulture;

    /// <summary>First day of the week, or null for the culture's.</summary>
    public DayOfWeek? FirstDayOfWeek { get; set; }

    public DateOnly? MinValue { get; set; }
    public DateOnly? MaxValue { get; set; }

    /// <summary>Dates that exist but cannot be booked. They stay focusable and are announced.</summary>
    public Func<DateOnly, bool>? IsDateUnavailable { get; set; }

    public WeekNumbering WeekNumbering { get; set; } = WeekNumbering.Culture;

    /// <summary>Source of today. Tests pass a fake provider.</summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;

    public DayOfWeek WeekStart => FirstDayOfWeek ?? Culture.DateTimeFormat.FirstDayOfWeek;

    public DateOnly Today => DateOnly.FromDateTime(TimeProvider.GetLocalNow().DateTime);

    public bool InRange(DateOnly date) => (MinValue is not { } min || date >= min) && (MaxValue is not { } max || date <= max);

    public bool IsUnavailable(DateOnly date) => IsDateUnavailable?.Invoke(date) ?? false;

    public bool IsSelectable(DateOnly date) => InRange(date) && !IsUnavailable(date);

    public DateOnly Clamp(DateOnly date)
    {
        if (MinValue is { } min && date < min) return min;
        if (MaxValue is { } max && date > max) return max;
        return date;
    }

    /// <summary>Two-letter weekday names from the first day of week, from DateTimeFormatInfo.ShortestDayNames.</summary>
    public IReadOnlyList<string> WeekdayNames()
    {
        var names = Culture.DateTimeFormat.ShortestDayNames;
        var start = (int)WeekStart;
        return [.. Enumerable.Range(0, 7).Select(i => names[(start + i) % 7])];
    }

    /// <summary>Full weekday names in the same order, for screen readers.</summary>
    public IReadOnlyList<string> WeekdayFullNames()
    {
        var names = Culture.DateTimeFormat.DayNames;
        var start = (int)WeekStart;
        return [.. Enumerable.Range(0, 7).Select(i => names[(start + i) % 7])];
    }

    public string MonthName(int month) => Culture.DateTimeFormat.GetMonthName(month);

    public string MonthShortName(int month) => Culture.DateTimeFormat.GetAbbreviatedMonthName(month);

    /// <summary>The full date as a screen reader should say it.</summary>
    public string Spoken(DateOnly date) => date.ToString("D", Culture);

    public int WeekOfYear(DateOnly date) => WeekNumbering == WeekNumbering.Iso
        ? ISOWeek.GetWeekOfYear(date.ToDateTime(TimeOnly.MinValue))
        : Culture.Calendar.GetWeekOfYear(date.ToDateTime(TimeOnly.MinValue), Culture.DateTimeFormat.CalendarWeekRule, WeekStart);

    /// <summary>The first cell of a 6 x 7 matrix: the week start on or before day 1.</summary>
    public DateOnly MatrixStart(int year, int month)
    {
        var first = new DateOnly(year, month, 1);
        var back = ((int)first.DayOfWeek - (int)WeekStart + 7) % 7;
        return first.AddDays(-back);
    }

    /// <summary>
    /// 42 cells for one month, always six rows. <paramref name="range"/> marks start, middle and end;
    /// <paramref name="selected"/> marks a single date.
    /// </summary>
    public DayCell[] BuildMonth(int year, int month, DateOnly? selected = null, DateRange? range = null,
        IReadOnlyDictionary<DateOnly, int>? events = null)
    {
        var start = MatrixStart(year, month);
        var today = Today;
        var cells = new DayCell[42];
        for (var i = 0; i < 42; i++)
        {
            var d = start.AddDays(i);
            var inRange = range is { } r && r.Contains(d);
            var isStart = range is { } r1 && d == r1.Start;
            var isEnd = range is { } r2 && d == r2.End;
            cells[i] = new DayCell(
                d,
                d.Day.ToString(Culture),
                d.Month != month,
                d == today,
                selected == d || isStart || isEnd,
                isStart,
                inRange && !isStart && !isEnd,
                isEnd,
                IsUnavailable(d),
                !InRange(d),
                events is not null && events.TryGetValue(d, out var n) ? n : 0,
                i % 7 == 0 ? WeekOfYear(d) : 0);
        }
        return cells;
    }

    /// <summary>Moves the focus date. Page moves keep the day, clamped to the month's length; the result is clamped to min/max.</summary>
    public DateOnly Move(DateOnly focus, CalendarMove move)
    {
        var offset = ((int)focus.DayOfWeek - (int)WeekStart + 7) % 7;
        var next = move switch
        {
            CalendarMove.PreviousDay => focus.AddDays(-1),
            CalendarMove.NextDay => focus.AddDays(1),
            CalendarMove.PreviousWeek => focus.AddDays(-7),
            CalendarMove.NextWeek => focus.AddDays(7),
            CalendarMove.WeekStart => focus.AddDays(-offset),
            CalendarMove.WeekEnd => focus.AddDays(6 - offset),
            CalendarMove.PreviousMonth => focus.AddMonths(-1),
            CalendarMove.NextMonth => focus.AddMonths(1),
            CalendarMove.PreviousYear => focus.AddYears(-1),
            CalendarMove.NextYear => focus.AddYears(1),
            _ => focus,
        };
        return Clamp(next);
    }

    /// <summary>True when an unavailable day lies inside <paramref name="range"/>.</summary>
    public bool HasUnavailable(DateRange range)
    {
        if (IsDateUnavailable is null) return false;
        for (var d = range.Start; d <= range.End; d = d.AddDays(1))
            if (IsDateUnavailable(d)) return true;
        return false;
    }
}

public enum RangeStep
{
    /// <summary>The first day was chosen; waiting for the second.</summary>
    Anchored,
    /// <summary>The range is complete and committed.</summary>
    Completed,
    /// <summary>The second day was refused (an unavailable day inside); still anchored.</summary>
    Rejected,
}

/// <summary>
/// The range state machine (maui/05): Idle → Anchored(d) → Complete(min, max) → Anchored(f).
/// Esc returns to the committed value. Only Complete writes a value.
/// </summary>
public sealed class RangeSelection
{
    public DateRange? Committed { get; private set; }
    public DateOnly? Anchor { get; private set; }
    public bool IsAnchored => Anchor is not null;

    public RangeStep Select(DateOnly date, CalendarEngine engine, bool allowsNonContiguous)
    {
        if (Anchor is not { } anchor)
        {
            Anchor = date;
            return RangeStep.Anchored;
        }
        var range = DateRange.Of(anchor, date);
        if (!allowsNonContiguous && engine.HasUnavailable(range)) return RangeStep.Rejected;
        Committed = range;
        Anchor = null;
        return RangeStep.Completed;
    }

    /// <summary>Drops a range in progress.</summary>
    public void Cancel() => Anchor = null;

    /// <summary>Sets the committed value from outside, ending any range in progress.</summary>
    public void Set(DateRange? value)
    {
        Committed = value;
        Anchor = null;
    }

    /// <summary>The range shown while anchored: from the anchor to the hovered or focused day.</summary>
    public DateRange? Tentative(DateOnly? toward) => Anchor is { } a ? DateRange.Of(a, toward ?? a) : null;
}

/// <summary>One editable part of a DateField or TimeField.</summary>
public enum SegmentKind
{
    Day,
    Month,
    Year,
    Hour,
    Minute,
    Second,
    DayPeriod,
}

/// <summary>Segment order, limits, stepping and typing rules for DateField and TimeField (maui/05, Segments).</summary>
public static class DateSegments
{
    /// <summary>Day, month and year in the order of the culture's short date pattern.</summary>
    public static IReadOnlyList<SegmentKind> DateOrder(CultureInfo culture)
    {
        var pattern = culture.DateTimeFormat.ShortDatePattern;
        var found = new List<(int At, SegmentKind Kind)>();
        void Find(char c, SegmentKind kind)
        {
            var at = pattern.IndexOf(c);
            found.Add((at < 0 ? int.MaxValue : at, kind));
        }
        Find('d', SegmentKind.Day);
        Find('M', SegmentKind.Month);
        Find('y', SegmentKind.Year);
        return [.. found.OrderBy(f => f.At).Select(f => f.Kind)];
    }

    /// <summary>True when the hour shows 1 to 12 with AM / PM.</summary>
    public static bool Uses12Hour(CultureInfo culture, HourCycle cycle) => cycle switch
    {
        HourCycle.H12 => true,
        HourCycle.H23 => false,
        _ => culture.DateTimeFormat.ShortTimePattern.Contains('h'),
    };

    public static IReadOnlyList<SegmentKind> TimeOrder(TimeGranularity granularity, bool twelveHour)
    {
        var list = new List<SegmentKind> { SegmentKind.Hour };
        if (granularity >= TimeGranularity.Minute) list.Add(SegmentKind.Minute);
        if (granularity >= TimeGranularity.Second) list.Add(SegmentKind.Second);
        if (twelveHour) list.Add(SegmentKind.DayPeriod);
        return list;
    }

    /// <summary>Smallest and largest value. Day allows 31 until month and year are known.</summary>
    public static (int Min, int Max) Limits(SegmentKind kind, bool twelveHour, int? month = null, int? year = null) => kind switch
    {
        SegmentKind.Day => (1, month is { } m ? DateTime.DaysInMonth(year ?? 2000, m) : 31),
        SegmentKind.Month => (1, 12),
        SegmentKind.Year => (1, 9999),
        SegmentKind.Hour => twelveHour ? (1, 12) : (0, 23),
        SegmentKind.Minute or SegmentKind.Second => (0, 59),
        _ => (0, 1),
    };

    /// <summary>Digits shown, for padding and for when typing moves on.</summary>
    public static int Digits(SegmentKind kind) => kind switch
    {
        SegmentKind.Year => 4,
        SegmentKind.DayPeriod => 0,
        _ => 2,
    };

    /// <summary>Arrow step with wrap (year clamps). An empty segment starts at <paramref name="start"/>.</summary>
    public static int Step(int? value, int delta, int min, int max, SegmentKind kind, int start)
    {
        if (value is not { } v) return Math.Clamp(start, min, max);
        if (kind == SegmentKind.Year) return Math.Clamp(v + delta, min, max);
        var span = max - min + 1;
        return min + ((v - min + delta) % span + span) % span;
    }

    /// <summary>
    /// Typing a digit: appends to what was typed into this segment while it still fits, else starts over.
    /// <paramref name="advance"/> is true when no further digit could fit, so focus moves to the next segment.
    /// </summary>
    public static int Type(int? typed, int digit, int max, int digits, out bool advance)
    {
        var next = typed is { } t && t * 10 + digit <= max && t.ToString(CultureInfo.InvariantCulture).Length < digits ? t * 10 + digit : digit;
        advance = next * 10 > max || next.ToString(CultureInfo.InvariantCulture).Length >= digits;
        return next;
    }

    /// <summary>Placeholder text: DD, MM, YYYY, HH, MM, SS, AM.</summary>
    public static string Placeholder(SegmentKind kind, CultureInfo culture) => kind switch
    {
        SegmentKind.Day => "DD",
        SegmentKind.Month => "MM",
        SegmentKind.Year => "YYYY",
        SegmentKind.Hour => "HH",
        SegmentKind.Minute => "MM",
        SegmentKind.Second => "SS",
        _ => culture.DateTimeFormat.AMDesignator is { Length: > 0 } am ? am : "AM",
    };

    /// <summary>The spoken name of a segment.</summary>
    public static string Name(SegmentKind kind) => kind switch
    {
        SegmentKind.DayPeriod => "AM PM",
        _ => kind.ToString(),
    };

    /// <summary>Hour of day 0–23 from a 12 hour value and a day period (0 AM, 1 PM).</summary>
    public static int To24(int hour12, int period) => hour12 % 12 + (period == 1 ? 12 : 0);

    /// <summary>A 0–23 hour as 1–12 and its day period.</summary>
    public static (int Hour, int Period) To12(int hour24) => (hour24 % 12 == 0 ? 12 : hour24 % 12, hour24 >= 12 ? 1 : 0);
}
