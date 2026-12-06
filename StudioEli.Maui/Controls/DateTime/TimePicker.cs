// Depends on: Controls/DateTime/TimeField.cs, Controls/DateTime/PickerSurface.cs, Controls/DateTime/DateParts.cs, Controls/Inputs/KeyInput.cs, Controls/Forms/IFormValueControl.cs
using System.Globalization;

namespace StudioEli;

/// <summary>
/// TimePicker is a TimeField with a clock button (prefab §3). The panel holds two or three scrolling columns —
/// hours, minutes in MinuteStep steps, AM / PM — with rows at row height; the current row takes selected-bg.
/// </summary>
public class TimePicker : ThemedView, IFormValueControl
{
    public static readonly BindableProperty ValueProperty = Prop<TimePicker, TimeOnly?>(nameof(Value), null, BindingMode.TwoWay,
        changed: (p, _, n) => p.OnValue(n));
    public static readonly BindableProperty IsOpenProperty = Prop<TimePicker, bool>(nameof(IsOpen), false, BindingMode.TwoWay,
        changed: (p, _, n) => p.Toggle(n));
    public static readonly BindableProperty PlacementProperty = Prop<TimePicker, Placement>(nameof(Placement), Placement.Bottom,
        changed: (p, _, n) => p._surface.Placement = n);
    public static readonly BindableProperty ShouldCloseOnSelectProperty = Prop<TimePicker, bool>(nameof(ShouldCloseOnSelect), false);
    public static readonly BindableProperty MinuteStepProperty = Prop<TimePicker, int>(nameof(MinuteStep), 5, structure: true);
    public static readonly BindableProperty HourCycleProperty = Prop<TimePicker, HourCycle>(nameof(HourCycle), HourCycle.Auto, structure: true);
    public static readonly BindableProperty LabelProperty = Prop<TimePicker, string>(nameof(Label), "");
    public static readonly BindableProperty ErrorProperty = Prop<TimePicker, string?>(nameof(Error), null);
    public static readonly BindableProperty IsRequiredProperty = Prop<TimePicker, bool>(nameof(IsRequired), false);
    public static readonly BindableProperty IsInvalidProperty = Prop<TimePicker, bool>(nameof(IsInvalid), false);
    public static readonly BindableProperty CultureProperty = Prop<TimePicker, CultureInfo?>(nameof(Culture), null, structure: true);
    public static readonly BindableProperty DensityProperty = Prop<TimePicker, Density>(nameof(Density), Density.Comfortable);

    public TimeOnly? Value { get => (TimeOnly?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public Placement Placement { get => (Placement)GetValue(PlacementProperty); set => SetValue(PlacementProperty, value); }
    /// <summary>Close after a minute row is chosen. Off by default: hour and minute are two choices.</summary>
    public bool ShouldCloseOnSelect { get => (bool)GetValue(ShouldCloseOnSelectProperty); set => SetValue(ShouldCloseOnSelectProperty, value); }
    /// <summary>Minutes between rows of the minute column and per arrow press in the field. Default 5.</summary>
    public int MinuteStep { get => (int)GetValue(MinuteStepProperty); set => SetValue(MinuteStepProperty, value); }
    public HourCycle HourCycle { get => (HourCycle)GetValue(HourCycleProperty); set => SetValue(HourCycleProperty, value); }
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string? Error { get => (string?)GetValue(ErrorProperty); set => SetValue(ErrorProperty, value); }
    public bool IsRequired { get => (bool)GetValue(IsRequiredProperty); set => SetValue(IsRequiredProperty, value); }
    public bool IsInvalid { get => (bool)GetValue(IsInvalidProperty); set => SetValue(IsInvalidProperty, value); }
    public CultureInfo? Culture { get => (CultureInfo?)GetValue(CultureProperty); set => SetValue(CultureProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }

    /// <summary>Source of now when a column is picked with no value yet.</summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;

    public event EventHandler<TimeOnly?>? ValueChanged;
    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    sealed record Column(SegmentKind Kind, ScrollView Scroll, List<(int Value, Cell Cell, Box Fill, TextBlock Text)> Rows);

    readonly TimeField _field = new();
    readonly SquareButton _trigger;
    readonly PickerSurface _surface = new();
    readonly HorizontalStackLayout _columns = new() { Spacing = 1 };
    readonly List<Column> _lists = [];
    bool _syncing;

    public TimePicker()
    {
        _trigger = new SquareButton(SymbolKind.Clock, "Open time list", () => IsOpen = !IsOpen) { IsFramed = false };
        _field.Trailing = _trigger;
        _field.ValueChanged += (_, v) =>
        {
            if (!_syncing) Value = v;
        };
        _field.FormBlurred += (_, _) =>
        {
            if (!IsOpen) FormBlurred?.Invoke(this, EventArgs.Empty);
        };
        _surface.Closed += (_, _) =>
        {
            IsOpen = false;
            _field.FocusControl();
        };
        Content = _field;
        Ready();
    }

    object? IFormValueControl.FormValue { get => Value; set => Value = value as TimeOnly?; }
    public bool FocusControl() => _field.FocusControl();

    CultureInfo Cult => Culture ?? CultureInfo.CurrentCulture;
    bool Twelve => DateSegments.Uses12Hour(Cult, HourCycle);
    double RowHeight => Density == Density.Compact ? Tokens.Dens.RowCompact : Tokens.Dens.RowComfortable;

    void Toggle(bool open)
    {
        if (open && !_surface.IsOpen)
        {
            if (!IsEnabled)
            {
                IsOpen = false;
                return;
            }
            Refresh();
            _surface.Open(_field.FieldFrame, _columns, Label);
            if (!_surface.IsOpen)
            {
                IsOpen = false;
                return;
            }
            Dispatcher.Dispatch(ScrollToCurrent);
        }
        else if (!open) _surface.Close();
    }

    void ScrollToCurrent()
    {
        foreach (var column in _lists)
        {
            var current = column.Rows.FirstOrDefault(r => r.Value == Current(column.Kind));
            if (current.Cell is not null) _ = column.Scroll.ScrollToAsync(current.Cell, ScrollToPosition.Center, false);
        }
    }

    int? Current(SegmentKind kind)
    {
        if (Value is not { } t) return null;
        var (h12, period) = DateSegments.To12(t.Hour);
        return kind switch
        {
            SegmentKind.Hour => Twelve ? h12 : t.Hour,
            SegmentKind.Minute => t.Minute,
            _ => period,
        };
    }

    void Pick(SegmentKind kind, int value)
    {
        var now = TimeOnly.FromDateTime(TimeProvider.GetLocalNow().DateTime);
        var t = Value ?? new TimeOnly(now.Hour, now.Minute / Math.Max(1, MinuteStep) * Math.Max(1, MinuteStep));
        var (h12, period) = DateSegments.To12(t.Hour);
        var next = kind switch
        {
            SegmentKind.Hour => new TimeOnly(Twelve ? DateSegments.To24(value, period) : value, t.Minute),
            SegmentKind.Minute => new TimeOnly(t.Hour, value),
            _ => new TimeOnly(DateSegments.To24(h12, value), t.Minute),
        };
        Value = next;
        if (kind == SegmentKind.Minute && ShouldCloseOnSelect) IsOpen = false;
    }

    protected override void Rebuild()
    {
        _columns.Clear();
        _lists.Clear();
        var step = Math.Clamp(MinuteStep, 1, 30);
        var hours = Twelve ? Enumerable.Range(1, 12) : Enumerable.Range(0, 24);
        AddColumn(SegmentKind.Hour, hours, v => v.ToString("00", Cult), "Hour");
        AddColumn(SegmentKind.Minute, Enumerable.Range(0, 60 / step).Select(i => i * step), v => v.ToString("00", Cult), "Minute");
        if (Twelve) AddColumn(SegmentKind.DayPeriod, [0, 1], v => v == 0 ? Cult.DateTimeFormat.AMDesignator : Cult.DateTimeFormat.PMDesignator, "AM PM");
    }

    void AddColumn(SegmentKind kind, IEnumerable<int> values, Func<int, string> text, string name)
    {
        var stack = new VerticalStackLayout();
        var rows = new List<(int, Cell, Box, TextBlock)>();
        foreach (var value in values)
        {
            var fill = new Box(Tokens.Key.Bg);
            var label = new TextBlock(Tokens.Text.Value, Tokens.Key.Ink, text(value)) { HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center };
            var cell = new Cell(new Grid { Children = { fill, label } });
            cell.Interaction = _ => Refresh();
            cell.Clicked += (_, _) => Pick(kind, value);
            SemanticProperties.SetDescription(cell, $"{name} {text(value)}");
            stack.Add(cell);
            rows.Add((value, cell, fill, label));
        }
        var scroll = new ScrollView { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Never, WidthRequest = kind == SegmentKind.DayPeriod ? 56 : 64 };
        _columns.Add(scroll);
        _lists.Add(new Column(kind, scroll, rows));
    }

    void OnValue(TimeOnly? value)
    {
        _syncing = true;
        _field.Value = value;
        _syncing = false;
        Refresh();
        ValueChanged?.Invoke(this, value);
        FormValueChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void Restyle()
    {
        var p = Palette;
        _field.Label = Label;
        _field.Error = Error;
        _field.IsRequired = IsRequired;
        _field.IsInvalid = IsInvalid;
        _field.Culture = Culture;
        _field.Density = Density;
        _field.HourCycle = HourCycle;
        _field.MinuteStep = MinuteStep;
        _field.TimeProvider = TimeProvider;
        _field.IsEnabled = IsEnabled;
        _trigger.Side = Density == Density.Compact ? Tokens.Dens.ControlCompact - 2 : Tokens.Dens.ControlComfortable - 4;
        _columns.BackgroundColor = p.RuleFaint;

        foreach (var column in _lists)
        {
            column.Scroll.HeightRequest = RowHeight * 5;
            column.Scroll.BackgroundColor = p.Bg;
            var current = Current(column.Kind);
            foreach (var (value, cell, fill, text) in column.Rows)
            {
                var selected = value == current;
                cell.HeightRequest = RowHeight;
                text.Type = p.IsExtremo ? Tokens.Text.ExBody.At(13) : Tokens.Text.Value;
                fill.Ink = selected ? Tokens.Trait.SelectedBg(p) : cell.Hovered ? Tokens.Key.Elevated : Tokens.Key.Bg;
                text.Ink = selected ? Tokens.Trait.SelectedFg(p) : Tokens.Key.Ink;
                SemanticProperties.SetHint(cell, selected ? "Selected" : "");
            }
        }
    }
}
