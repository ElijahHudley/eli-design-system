// Depends on: Controls/DateTime/DateField.cs, Controls/DateTime/Calendar.cs, Controls/DateTime/PickerSurface.cs, Controls/DateTime/DateParts.cs, Controls/Actions.cs (Button, Chip), Controls/Forms/IFormValueControl.cs
using System.Globalization;

namespace StudioEli;

/// <summary>Shared parts of DatePicker and DateRangePicker: the open state, placement and the surface.</summary>
public abstract class DatePickerBase : ThemedView, IFormValueControl
{
    public static readonly BindableProperty IsOpenProperty = Prop<DatePickerBase, bool>(nameof(IsOpen), false, BindingMode.TwoWay,
        changed: (p, _, n) => p.Toggle(n));
    public static readonly BindableProperty PlacementProperty = Prop<DatePickerBase, Placement>(nameof(Placement), Placement.Bottom,
        changed: (p, _, n) => p.Surface.Placement = n);
    public static readonly BindableProperty ShouldCloseOnSelectProperty = Prop<DatePickerBase, bool>(nameof(ShouldCloseOnSelect), true);
    public static readonly BindableProperty LabelProperty = Prop<DatePickerBase, string>(nameof(Label), "");
    public static readonly BindableProperty ErrorProperty = Prop<DatePickerBase, string?>(nameof(Error), null);
    public static readonly BindableProperty IsRequiredProperty = Prop<DatePickerBase, bool>(nameof(IsRequired), false);
    public static readonly BindableProperty IsInvalidProperty = Prop<DatePickerBase, bool>(nameof(IsInvalid), false);
    public static readonly BindableProperty MinValueProperty = Prop<DatePickerBase, DateOnly?>(nameof(MinValue), null);
    public static readonly BindableProperty MaxValueProperty = Prop<DatePickerBase, DateOnly?>(nameof(MaxValue), null);
    public static readonly BindableProperty IsDateUnavailableProperty = Prop<DatePickerBase, Func<DateOnly, bool>?>(nameof(IsDateUnavailable), null);
    public static readonly BindableProperty FirstDayOfWeekProperty = Prop<DatePickerBase, DayOfWeek?>(nameof(FirstDayOfWeek), null);
    public static readonly BindableProperty CultureProperty = Prop<DatePickerBase, CultureInfo?>(nameof(Culture), null);
    public static readonly BindableProperty DensityProperty = Prop<DatePickerBase, Density>(nameof(Density), Density.Comfortable);
    public static readonly BindableProperty IsClearableProperty = Prop<DatePickerBase, bool>(nameof(IsClearable), true);

    /// <summary>Whether the calendar panel is open.</summary>
    public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public Placement Placement { get => (Placement)GetValue(PlacementProperty); set => SetValue(PlacementProperty, value); }
    /// <summary>Close the panel once a day (or a range) is chosen.</summary>
    public bool ShouldCloseOnSelect { get => (bool)GetValue(ShouldCloseOnSelectProperty); set => SetValue(ShouldCloseOnSelectProperty, value); }
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string? Error { get => (string?)GetValue(ErrorProperty); set => SetValue(ErrorProperty, value); }
    public bool IsRequired { get => (bool)GetValue(IsRequiredProperty); set => SetValue(IsRequiredProperty, value); }
    public bool IsInvalid { get => (bool)GetValue(IsInvalidProperty); set => SetValue(IsInvalidProperty, value); }
    public DateOnly? MinValue { get => (DateOnly?)GetValue(MinValueProperty); set => SetValue(MinValueProperty, value); }
    public DateOnly? MaxValue { get => (DateOnly?)GetValue(MaxValueProperty); set => SetValue(MaxValueProperty, value); }
    public Func<DateOnly, bool>? IsDateUnavailable { get => (Func<DateOnly, bool>?)GetValue(IsDateUnavailableProperty); set => SetValue(IsDateUnavailableProperty, value); }
    public DayOfWeek? FirstDayOfWeek { get => (DayOfWeek?)GetValue(FirstDayOfWeekProperty); set => SetValue(FirstDayOfWeekProperty, value); }
    public CultureInfo? Culture { get => (CultureInfo?)GetValue(CultureProperty); set => SetValue(CultureProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }
    /// <summary>Shows CLEAR in the panel footer.</summary>
    public bool IsClearable { get => (bool)GetValue(IsClearableProperty); set => SetValue(IsClearableProperty, value); }

    /// <summary>Source of today for the calendar, the fields and the presets.</summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;

    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    internal readonly PickerSurface Surface = new();
    private protected readonly SquareButton Trigger;
    protected bool Syncing;

    protected DatePickerBase()
    {
        Trigger = new SquareButton(SymbolKind.Calendar, "Open calendar", () => IsOpen = !IsOpen) { IsFramed = false };
        Surface.Closed += (_, _) =>
        {
            IsOpen = false;
            FocusControl();
        };
    }

    public abstract object? FormValue { get; set; }
    public abstract bool FocusControl();

    protected abstract View Anchor { get; }
    protected abstract View Panel { get; }
    protected abstract string PanelTitle { get; }

    /// <summary>Called just before the panel opens: copy the value and limits into the calendar.</summary>
    protected abstract void Prepare();

    protected void RaiseValueChanged() => FormValueChanged?.Invoke(this, EventArgs.Empty);
    protected void RaiseBlurred() => FormBlurred?.Invoke(this, EventArgs.Empty);

    protected DateOnly Today => DateOnly.FromDateTime(TimeProvider.GetLocalNow().DateTime);

    void Toggle(bool open)
    {
        if (open && !Surface.IsOpen)
        {
            if (!IsEnabled)
            {
                IsOpen = false;
                return;
            }
            Prepare();
            Surface.Open(Anchor, Panel, PanelTitle);
            if (!Surface.IsOpen) IsOpen = false;
        }
        else if (!open) Surface.Close();
    }

    protected void ApplyCalendar(CalendarBase calendar)
    {
        calendar.MinValue = MinValue;
        calendar.MaxValue = MaxValue;
        calendar.IsDateUnavailable = IsDateUnavailable;
        calendar.FirstDayOfWeek = FirstDayOfWeek;
        calendar.Culture = Culture;
        calendar.Density = Density;
        calendar.TimeProvider = TimeProvider;
    }

    protected static Button FooterButton(string text, ButtonVariant variant, Action action)
    {
        var button = new Button { Text = text, Variant = variant, Size = ButtonSize.Sm };
        button.Clicked += (_, _) => action();
        return button;
    }
}

/// <summary>
/// DatePicker is a DateField with a calendar button (prefab §3). The calendar opens in a popover with a pointer
/// and in a bottom sheet on touch below 720. Footer: TODAY, and CLEAR when clearable.
/// </summary>
public class DatePicker : DatePickerBase
{
    public static readonly BindableProperty ValueProperty = Prop<DatePicker, DateOnly?>(nameof(Value), null, BindingMode.TwoWay,
        changed: (p, _, n) => p.OnValue(n));

    public DateOnly? Value { get => (DateOnly?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    public event EventHandler<DateOnly?>? ValueChanged;

    readonly DateField _field = new();
    readonly Calendar _calendar = new();
    readonly Button _clear;
    readonly VerticalStackLayout _panel;

    public DatePicker()
    {
        _field.Trailing = Trigger;
        _field.ValueChanged += (_, v) =>
        {
            if (!Syncing) Value = v;
        };
        _field.FormBlurred += (_, _) =>
        {
            if (!IsOpen) RaiseBlurred();
        };
        _calendar.ValueChanged += (_, v) =>
        {
            if (Syncing) return;
            Value = v;
            if (ShouldCloseOnSelect) IsOpen = false;
        };
        _clear = FooterButton("CLEAR", ButtonVariant.Text, () =>
        {
            Value = null;
            if (ShouldCloseOnSelect) IsOpen = false;
        });
        var footer = new HorizontalStackLayout
        {
            Spacing = Tokens.Space.S8,
            Children =
            {
                FooterButton("TODAY", ButtonVariant.Ghost, () =>
                {
                    var today = Today;
                    if (!_calendar.IsEnabled || (MinValue is { } min && today < min) || (MaxValue is { } max && today > max)) return;
                    Value = today;
                    if (ShouldCloseOnSelect) IsOpen = false;
                    else _calendar.FocusDate(today);
                }),
                _clear,
            },
        };
        _panel = new VerticalStackLayout { Spacing = Tokens.Space.S12, Children = { _calendar, footer } };
        Content = _field;
        Ready();
    }

    public override object? FormValue { get => Value; set => Value = value as DateOnly?; }

    public override bool FocusControl() => _field.FocusControl();

    protected override View Anchor => _field.FieldFrame;
    protected override View Panel => _panel;
    protected override string PanelTitle => Label;

    protected override void Prepare()
    {
        ApplyCalendar(_calendar);
        Syncing = true;
        _calendar.Value = Value;
        _calendar.DisplayMonth = Value ?? Today;
        Syncing = false;
        _calendar.FocusControl();
        if (Value is { } v) _calendar.FocusDate(v);
    }

    void OnValue(DateOnly? value)
    {
        Syncing = true;
        _field.Value = value;
        _calendar.Value = value;
        Syncing = false;
        ValueChanged?.Invoke(this, value);
        RaiseValueChanged();
    }

    protected override void Restyle()
    {
        _field.Label = Label;
        _field.Error = Error;
        _field.IsRequired = IsRequired;
        _field.IsInvalid = IsInvalid;
        _field.MinValue = MinValue;
        _field.MaxValue = MaxValue;
        _field.Culture = Culture;
        _field.Density = Density;
        _field.TimeProvider = TimeProvider;
        _field.IsEnabled = IsEnabled;
        _clear.IsVisible = IsClearable;
        Trigger.Side = Density == Density.Compact ? Tokens.Dens.ControlCompact - 2 : Tokens.Dens.ControlComfortable - 4;
    }
}

/// <summary>
/// DateRangePicker: two DateFields joined by an em dash, and a RangeCalendar (two months at 720 and wider)
/// with preset chips TODAY, 7 D, 30 D and THIS MONTH.
/// </summary>
public class DateRangePicker : DatePickerBase
{
    public static readonly BindableProperty ValueProperty = Prop<DateRangePicker, DateRange?>(nameof(Value), null, BindingMode.TwoWay,
        changed: (p, _, n) => p.OnValue(n));
    public static readonly BindableProperty AllowsNonContiguousRangesProperty = Prop<DateRangePicker, bool>(nameof(AllowsNonContiguousRanges), false);
    public static readonly BindableProperty ShowPresetsProperty = Prop<DateRangePicker, bool>(nameof(ShowPresets), true);

    public DateRange? Value { get => (DateRange?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public bool AllowsNonContiguousRanges { get => (bool)GetValue(AllowsNonContiguousRangesProperty); set => SetValue(AllowsNonContiguousRangesProperty, value); }
    public bool ShowPresets { get => (bool)GetValue(ShowPresetsProperty); set => SetValue(ShowPresetsProperty, value); }

    public event EventHandler<DateRange?>? ValueChanged;

    static readonly TextStyle MessageType = Tokens.Text.Label.Tracked(.14);

    readonly TextBlock _label = new(Tokens.Text.Label, Tokens.Key.InkMuted);
    readonly TextBlock _required = new(Tokens.Text.Label, Tokens.Key.AccentText, "*");
    readonly HorizontalStackLayout _labelRow = new() { Spacing = Tokens.Space.S4 };
    readonly DateField _start = new();
    readonly DateField _end = new();
    readonly TextBlock _dash = new(Tokens.Text.Value, Tokens.Key.InkFaint, "—") { VerticalOptions = LayoutOptions.Center };
    readonly Grid _fields = new() { ColumnSpacing = Tokens.Space.S8 };
    readonly TextBlock _message = new(MessageType, Tokens.Key.StatusErrorText) { IsVisible = false };
    readonly RangeCalendar _calendar = new();
    readonly FlexLayout _presets = new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
    readonly Button _clear;
    readonly VerticalStackLayout _panel;

    public DateRangePicker()
    {
        _end.Trailing = Trigger;
        _fields.ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto), new(GridLength.Star)];
        _fields.Add(_start, 0);
        _fields.Add(_dash, 1);
        _fields.Add(_end, 2);
        _labelRow.Add(_label);
        _labelRow.Add(_required);

        _start.ValueChanged += (_, _) => FieldsChanged();
        _end.ValueChanged += (_, _) => FieldsChanged();
        _start.FormBlurred += (_, _) => Blurred();
        _end.FormBlurred += (_, _) => Blurred();
        _calendar.ValueChanged += (_, v) =>
        {
            if (Syncing) return;
            Value = v;
            if (ShouldCloseOnSelect) IsOpen = false;
        };

        AddPreset("TODAY", t => new DateRange(t, t));
        AddPreset("7 D", t => new DateRange(t.AddDays(-6), t));
        AddPreset("30 D", t => new DateRange(t.AddDays(-29), t));
        AddPreset("THIS MONTH", t => new DateRange(new DateOnly(t.Year, t.Month, 1), new DateOnly(t.Year, t.Month, DateTime.DaysInMonth(t.Year, t.Month))));

        _clear = FooterButton("CLEAR", ButtonVariant.Text, () =>
        {
            Value = null;
            if (ShouldCloseOnSelect) IsOpen = false;
        });
        _panel = new VerticalStackLayout { Spacing = Tokens.Space.S12, Children = { _presets, _calendar, _clear } };
        _clear.HorizontalOptions = LayoutOptions.Start;
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { _labelRow, _fields, _message } };
        Ready();
    }

    void AddPreset(string text, Func<DateOnly, DateRange> range)
    {
        var chip = new Chip { Text = text, Margin = new Thickness(0, 0, Tokens.Space.S6, Tokens.Space.S6) };
        chip.Clicked += (_, _) =>
        {
            var r = range(Today);
            if (!AllowsNonContiguousRanges && _calendar.IsDateUnavailable is not null && Enumerable.Range(0, r.Days).Any(i => _calendar.IsDateUnavailable(r.Start.AddDays(i))))
            {
                SemanticScreenReader.Default.Announce("Range includes an unavailable day");
                return;
            }
            Value = r;
            if (ShouldCloseOnSelect) IsOpen = false;
        };
        _presets.Add(chip);
    }

    public override object? FormValue { get => Value; set => Value = value as DateRange?; }

    public override bool FocusControl() => _start.FocusControl();

    protected override View Anchor => _fields;
    protected override View Panel => _panel;
    protected override string PanelTitle => Label;

    void Blurred()
    {
        if (!IsOpen) RaiseBlurred();
    }

    void FieldsChanged()
    {
        if (Syncing) return;
        if (_start.Value is { } a && _end.Value is { } b) Value = DateRange.Of(a, b);
        else if (_start.Value is null && _end.Value is null) Value = null;
    }

    protected override void Prepare()
    {
        ApplyCalendar(_calendar);
        _calendar.AllowsNonContiguousRanges = AllowsNonContiguousRanges;
        var host = OverlayHost.For(this);
        _calendar.VisibleMonths = host is not null && host.Width >= Tokens.Bp.Compact ? 2 : 1;
        Syncing = true;
        _calendar.Value = Value;
        _calendar.DisplayMonth = Value?.Start ?? Today;
        Syncing = false;
        _calendar.FocusControl();
        if (Value is { } v) _calendar.FocusDate(v.Start);
    }

    void OnValue(DateRange? value)
    {
        Syncing = true;
        _start.Value = value?.Start;
        _end.Value = value?.End;
        _calendar.Value = value;
        Syncing = false;
        ValueChanged?.Invoke(this, value);
        RaiseValueChanged();
    }

    protected override void Restyle()
    {
        var p = Palette;
        var hasError = !string.IsNullOrEmpty(Error);
        _label.Text = Label;
        _label.Type = _required.Type = Tokens.Trait.FieldLabel(p);
        _label.Ink = Tokens.Trait.FieldLabelInk(p);
        _labelRow.IsVisible = !string.IsNullOrEmpty(Label);
        _required.IsVisible = IsRequired;
        _message.Text = hasError ? $"! {Error}" : "";
        _message.IsVisible = hasError;
        foreach (var field in new[] { _start, _end })
        {
            field.IsInvalid = hasError || IsInvalid;
            field.MinValue = MinValue;
            field.MaxValue = MaxValue;
            field.Culture = Culture;
            field.Density = Density;
            field.TimeProvider = TimeProvider;
            field.IsEnabled = IsEnabled;
        }
        SemanticProperties.SetDescription(_start, $"{Label} start");
        SemanticProperties.SetDescription(_end, $"{Label} end");
        _presets.IsVisible = ShowPresets;
        _clear.IsVisible = IsClearable;
        foreach (var child in _presets.Children)
            if (child is Chip chip) chip.Density = Density;
        Trigger.Side = Density == Density.Compact ? Tokens.Dens.ControlCompact - 2 : Tokens.Dens.ControlComfortable - 4;
    }
}
