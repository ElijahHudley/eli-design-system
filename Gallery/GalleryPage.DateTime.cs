using StudioEli;
using DatePicker = StudioEli.DatePicker;
using TimePicker = StudioEli.TimePicker;
using Calendar = StudioEli.Calendar;
using Button = StudioEli.Button;

namespace design_system.Gallery;

public partial class GalleryPage
{
    IEnumerable<View> DateTimeSections()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        static bool Weekend(DateOnly d) => d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

        yield return Section("DATE STRIP",
            new DateStrip { SelectedDate = today.AddDays(2), IsDateUnavailable = d => d.DayOfWeek == DayOfWeek.Sunday },
            new DateStrip { Density = Density.Compact, DayCount = 10 });

        var events = new Dictionary<DateOnly, int> { [today.AddDays(1)] = 1, [today.AddDays(3)] = 2, [today.AddDays(8)] = 5 };
        var picked = Caption($"Selected {today:yyyy-MM-dd}");
        var calendar = new Calendar { Value = today, Events = events, IsDateUnavailable = d => d.Day == 13, MinValue = today.AddMonths(-6), MaxValue = today.AddMonths(6) };
        calendar.ValueChanged += (_, v) =>
        {
            picked.Text = v is { } d ? $"Selected {d:yyyy-MM-dd}" : "";
            picked.IsVisible = v is not null;
        };
        yield return Section("CALENDAR",
            Row(calendar, new Calendar { Density = Density.Compact, ShowWeekNumbers = true, FirstDayOfWeek = DayOfWeek.Monday }),
            picked);

        var range = new RangeCalendar { VisibleMonths = 2, IsDateUnavailable = Weekend, AllowsNonContiguousRanges = true, Value = new DateRange(today, today.AddDays(4)) };
        yield return Section("RANGE CALENDAR", range,
            new RangeCalendar { IsDateUnavailable = Weekend, Density = Density.Compact });

        yield return Section("DATE FIELD · TIME FIELD",
            Row(new DateField { Label = "Release date", Value = today, WidthRequest = 240 },
                new DateField { Label = "Born", IsRequired = true, Error = "Enter a date", WidthRequest = 240 },
                new DateField { Label = "Locked", Value = today, IsEnabled = false, WidthRequest = 240 }),
            Row(new TimeField { Label = "Start", Value = new TimeOnly(9, 30), WidthRequest = 200 },
                new TimeField { Label = "Cue", Granularity = TimeGranularity.Second, HourCycle = HourCycle.H23, WidthRequest = 200 },
                new TimeField { Label = "Doors", HourCycle = HourCycle.H12, Value = new TimeOnly(19, 0), Density = Density.Compact, WidthRequest = 200 }));

        yield return Section("PICKERS",
            Row(new DatePicker { Label = "Session", Value = today, WidthRequest = 260 },
                new DatePicker { Label = "Deadline", IsDateUnavailable = Weekend, MinValue = today, WidthRequest = 260 },
                new TimePicker { Label = "Call time", Value = new TimeOnly(10, 15), WidthRequest = 220 }),
            new DateRangePicker { Label = "Tour dates", Value = new DateRange(today, today.AddDays(6)), WidthRequest = 540, HorizontalOptions = LayoutOptions.Start });

        yield return Section("CLOCKS",
            Row(new DigitalClock(),
                new DigitalClock { Size = 44, ShowSeconds = false, Label = "TOKYO", TimeZone = Zone("Asia/Tokyo") },
                new AnalogClock { Numerals = ClockNumerals.Quarters, ShowLabel = true },
                new AnalogClock { Size = 96, ShowSeconds = false }));

        var countdown = new Countdown { Duration = TimeSpan.FromSeconds(15), Label = "Recording starts", WidthRequest = 240 };
        var toggle = new Button { Text = "START", Variant = ButtonVariant.Secondary, Size = ButtonSize.Sm };
        toggle.Clicked += (_, _) => countdown.IsRunning = !countdown.IsRunning;
        countdown.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Countdown.IsRunning)) toggle.Text = countdown.IsRunning ? "PAUSE" : "START";
        };
        var reset = new Button { Text = "RESET", Variant = ButtonVariant.Text, Size = ButtonSize.Sm };
        reset.Clicked += (_, _) => countdown.Reset();
        countdown.Completed += (_, _) => _toasts.Show("Recording");
        yield return Section("COUNTDOWN", countdown, Row(toggle, reset));

        yield return Section("STOPWATCH", new StopwatchTimer());
    }

    static TimeZoneInfo? Zone(string id) => TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) ? zone : null;
}
