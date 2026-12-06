// Depends on: Controls/DateTime/CalendarEngine.cs, Controls/DateTime/DateParts.cs, Controls/Inputs/KeyInput.cs, Controls/Forms/IFormValueControl.cs
using System.Globalization;

namespace StudioEli;

/// <summary>
/// DateStrip picks a day from a short horizontal run (K18): square-cornered day cells with the weekday over a
/// Condensed numeral. The selected day takes the selected-bg trait; unavailable days are struck through.
/// </summary>
public class DateStrip : ThemedView, IFormValueControl
{
    public static readonly BindableProperty StartProperty = Prop<DateStrip, DateOnly?>(nameof(Start), null, structure: true);
    public static readonly BindableProperty DayCountProperty = Prop<DateStrip, int>(nameof(DayCount), 14, structure: true);
    public static readonly BindableProperty SelectedDateProperty = Prop<DateStrip, DateOnly?>(nameof(SelectedDate), null, BindingMode.TwoWay,
        changed: (s, _, n) =>
        {
            s.SelectionChanged?.Invoke(s, n);
            s.FormValueChanged?.Invoke(s, EventArgs.Empty);
        });
    public static readonly BindableProperty IsDateUnavailableProperty = Prop<DateStrip, Func<DateOnly, bool>?>(nameof(IsDateUnavailable), null);
    public static readonly BindableProperty CultureProperty = Prop<DateStrip, CultureInfo?>(nameof(Culture), null, structure: true);
    public static readonly BindableProperty DensityProperty = Prop<DateStrip, Density>(nameof(Density), Density.Comfortable);
    public static readonly BindableProperty IsInvalidProperty = Prop<DateStrip, bool>(nameof(IsInvalid), false);

    /// <summary>The first day shown, or null for today.</summary>
    public DateOnly? Start { get => (DateOnly?)GetValue(StartProperty); set => SetValue(StartProperty, value); }
    public int DayCount { get => (int)GetValue(DayCountProperty); set => SetValue(DayCountProperty, value); }
    public DateOnly? SelectedDate { get => (DateOnly?)GetValue(SelectedDateProperty); set => SetValue(SelectedDateProperty, value); }
    /// <summary>Days that cannot be chosen. They stay visible, struck through, and are announced as unavailable.</summary>
    public Func<DateOnly, bool>? IsDateUnavailable { get => (Func<DateOnly, bool>?)GetValue(IsDateUnavailableProperty); set => SetValue(IsDateUnavailableProperty, value); }
    /// <summary>Culture of the weekday names, or null for the current culture.</summary>
    public CultureInfo? Culture { get => (CultureInfo?)GetValue(CultureProperty); set => SetValue(CultureProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }
    public bool IsInvalid { get => (bool)GetValue(IsInvalidProperty); set => SetValue(IsInvalidProperty, value); }

    /// <summary>Source of today. Tests pass a fake provider.</summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;

    public event EventHandler<DateOnly?>? SelectionChanged;
    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    sealed record Day(DateOnly Date, Cell Cell, Panel Frame, TextBlock Weekday, TextBlock Number, StrikeMark Strike, FocusRing Ring);

    readonly HorizontalStackLayout _row = new() { Spacing = Tokens.Space.S8 };
    readonly ScrollView _scroll = new() { Orientation = ScrollOrientation.Horizontal, HorizontalScrollBarVisibility = ScrollBarVisibility.Never };
    readonly List<Day> _days = [];
    DateOnly? _focus;

    public DateStrip()
    {
        _scroll.Content = _row;
        Content = _scroll;
        KeyInput.Attach(this, OnKey, focused =>
        {
            Refresh();
            if (!focused) FormBlurred?.Invoke(this, EventArgs.Empty);
        });
        Ready();
    }

    object? IFormValueControl.FormValue { get => SelectedDate; set => SelectedDate = value as DateOnly?; }
    public bool FocusControl() => KeyInput.Focus(this);

    CultureInfo Cult => Culture ?? CultureInfo.CurrentCulture;

    bool Unavailable(DateOnly d) => IsDateUnavailable?.Invoke(d) ?? false;

    protected override void Rebuild()
    {
        _row.Clear();
        _days.Clear();
        var start = Start ?? DateOnly.FromDateTime(TimeProvider.GetLocalNow().DateTime);
        for (var i = 0; i < Math.Max(1, DayCount); i++)
        {
            var date = start.AddDays(i);
            var weekday = new TextBlock(Tokens.Text.Label, Tokens.Key.Ink, Cult.DateTimeFormat.GetAbbreviatedDayName(date.DayOfWeek)) { HorizontalTextAlignment = TextAlignment.Center };
            var number = new TextBlock(DateStyle.Numerals(32), Tokens.Key.Ink, date.Day.ToString("00", Cult)) { HorizontalTextAlignment = TextAlignment.Center };
            var strike = new StrikeMark();
            var frame = new Panel { Content = new VerticalStackLayout { Spacing = Tokens.Space.S4, VerticalOptions = LayoutOptions.Center, Children = { weekday, number } } };
            var ring = new FocusRing { IsInside = true };
            var cell = new Cell(new Grid { Children = { frame, strike, ring } });
            cell.Interaction = c =>
            {
                c.Press(frame);
                Refresh();
            };
            cell.Clicked += (_, _) =>
            {
                KeyInput.PointerUsed();
                if (!Platform.IsTouch) KeyInput.Focus(this);
                Choose(date);
            };
            _row.Add(cell);
            _days.Add(new Day(date, cell, frame, weekday, number, strike, ring));
        }
    }

    void Choose(DateOnly date)
    {
        _focus = date;
        if (!IsEnabled || Unavailable(date)) return;
        SelectedDate = date;
    }

    bool OnKey(KeyPress k)
    {
        if (_days.Count == 0) return false;
        var index = _days.FindIndex(d => d.Date == (_focus ?? SelectedDate ?? _days[0].Date));
        if (index < 0) index = 0;
        var next = k.Key switch
        {
            KeyName.Left => index - 1,
            KeyName.Right => index + 1,
            KeyName.Home => 0,
            KeyName.End => _days.Count - 1,
            _ => -2,
        };
        if (k.Key is KeyName.Enter or KeyName.Space)
        {
            Choose(_days[index].Date);
            return true;
        }
        if (next == -2) return false;
        next = Math.Clamp(next, 0, _days.Count - 1);
        _focus = _days[next].Date;
        // Arrows move the selection directly when the day can be chosen (one tab stop, arrows move).
        if (!Unavailable(_focus.Value)) SelectedDate = _focus;
        else Refresh();
        _ = _scroll.ScrollToAsync(_days[next].Cell, ScrollToPosition.MakeVisible, !Motion.Reduced);
        return true;
    }

    protected override void Restyle()
    {
        var p = Palette;
        var compact = Density == Density.Compact;
        var keyFocus = KeyInput.HasFocus(this);
        foreach (var day in _days)
        {
            var unavailable = Unavailable(day.Date);
            var selected = SelectedDate == day.Date;
            day.Frame.WidthRequest = compact ? 44 : 60;
            day.Frame.HeightRequest = compact ? 56 : 76;
            day.Number.Type = DateStyle.Numerals(compact ? 22 : 32);
            day.Weekday.Type = p.IsExtremo ? Tokens.Text.ExLabel : Tokens.Text.Label;
            day.Frame.FillInk = selected && IsEnabled ? Tokens.Trait.SelectedBg(p) : day.Cell.Hovered && !unavailable && IsEnabled ? Tokens.Key.Elevated : null;
            day.Frame.StrokeInk = !IsEnabled || unavailable ? Tokens.Key.Rule
                : selected ? Tokens.Trait.SelectedBg(p)
                : IsInvalid ? Tokens.Trait.ErrorBorder(p) : Tokens.Key.Line;
            day.Weekday.Ink = day.Number.Ink = !IsEnabled || unavailable ? Tokens.Key.InkFaint : selected ? Tokens.Trait.SelectedFg(p) : Tokens.Key.Ink;
            day.Strike.IsVisible = unavailable;
            day.Ring.Update(keyFocus && day.Date == (_focus ?? SelectedDate));
            day.Cell.InputTransparent = !IsEnabled;
            SemanticProperties.SetDescription(day.Cell, day.Date.ToString("D", Cult));
            SemanticProperties.SetHint(day.Cell, unavailable ? "Unavailable" : selected ? "Selected" : "");
        }
    }
}
