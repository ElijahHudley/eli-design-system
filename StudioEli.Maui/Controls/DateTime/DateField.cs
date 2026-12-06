// Depends on: Controls/DateTime/SegmentedField.cs, Controls/DateTime/CalendarEngine.cs
namespace StudioEli;

/// <summary>
/// DateField enters a date by segments in the culture's order (prefab §2): DD, MM, YYYY. An impossible date
/// (31 Feb) or one outside the limits shows the invalid border and does not write Value.
/// </summary>
public class DateField : SegmentedField
{
    public static readonly BindableProperty ValueProperty = Prop<DateField, DateOnly?>(nameof(Value), null, BindingMode.TwoWay,
        changed: (f, _, n) =>
        {
            f.Reload();
            f.ValueChanged?.Invoke(f, n);
            f.RaiseValueChanged();
        });
    public static readonly BindableProperty MinValueProperty = Prop<DateField, DateOnly?>(nameof(MinValue), null);
    public static readonly BindableProperty MaxValueProperty = Prop<DateField, DateOnly?>(nameof(MaxValue), null);

    /// <summary>The date, or null while the segments are empty or incomplete.</summary>
    public DateOnly? Value { get => (DateOnly?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public DateOnly? MinValue { get => (DateOnly?)GetValue(MinValueProperty); set => SetValue(MinValueProperty, value); }
    public DateOnly? MaxValue { get => (DateOnly?)GetValue(MaxValueProperty); set => SetValue(MaxValueProperty, value); }

    /// <summary>Source of today, used when an empty segment is stepped.</summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;

    public event EventHandler<DateOnly?>? ValueChanged;

    bool _impossible;

    public DateField() => Ready();

    public override object? FormValue { get => Value; set => Value = value as DateOnly?; }

    protected override bool IsImpossible => _impossible;

    protected override IReadOnlyList<SegmentKind> Order => DateSegments.DateOrder(Cult);

    protected override string Separator(SegmentKind before) => Cult.DateTimeFormat.DateSeparator;

    protected override (int Min, int Max) LimitsOf(SegmentKind kind) =>
        DateSegments.Limits(kind, false, this[SegmentKind.Month], this[SegmentKind.Year]);

    protected override int StartValue(SegmentKind kind)
    {
        var today = DateOnly.FromDateTime(TimeProvider.GetLocalNow().DateTime);
        return kind switch { SegmentKind.Day => today.Day, SegmentKind.Month => today.Month, _ => today.Year };
    }

    protected override void Load()
    {
        _impossible = false;
        this[SegmentKind.Day] = Value?.Day;
        this[SegmentKind.Month] = Value?.Month;
        this[SegmentKind.Year] = Value?.Year;
    }

    protected override void Commit()
    {
        _impossible = false;
        if (!IsComplete)
        {
            Value = null;
            return;
        }
        int d = this[SegmentKind.Day]!.Value, m = this[SegmentKind.Month]!.Value, y = this[SegmentKind.Year]!.Value;
        if (d > DateTime.DaysInMonth(y, m))
        {
            _impossible = true;
            return;
        }
        var date = new DateOnly(y, m, d);
        if ((MinValue is { } min && date < min) || (MaxValue is { } max && date > max))
        {
            _impossible = true;
            return;
        }
        Value = date;
    }
}
