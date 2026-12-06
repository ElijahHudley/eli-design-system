// Depends on: Controls/DateTime/CalendarEngine.cs, Controls/DateTime/DateParts.cs, Controls/Inputs/KeyInput.cs, Controls/Inputs/Symbol.cs, Controls/Forms/IFormValueControl.cs
using System.Globalization;
using System.Windows.Input;

namespace StudioEli;

/// <summary>
/// The shared month grid of Calendar and RangeCalendar (prefab §1): header with month in Display and the
/// year · month code, two-letter weekday row, 6 × 7 square cells on 1 px rule-faint lines, numbers top-left.
/// Pressing the title drills up to months, then years. One tab stop; arrows move the focused day.
/// </summary>
public abstract class CalendarBase : ThemedView, IFormValueControl
{
    public static readonly BindableProperty MinValueProperty = Prop<CalendarBase, DateOnly?>(nameof(MinValue), null);
    public static readonly BindableProperty MaxValueProperty = Prop<CalendarBase, DateOnly?>(nameof(MaxValue), null);
    public static readonly BindableProperty IsDateUnavailableProperty = Prop<CalendarBase, Func<DateOnly, bool>?>(nameof(IsDateUnavailable), null);
    public static readonly BindableProperty FirstDayOfWeekProperty = Prop<CalendarBase, DayOfWeek?>(nameof(FirstDayOfWeek), null, structure: true);
    public static readonly BindableProperty VisibleMonthsProperty = Prop<CalendarBase, int>(nameof(VisibleMonths), 1, structure: true);
    public static readonly BindableProperty ShowOutsideDaysProperty = Prop<CalendarBase, bool>(nameof(ShowOutsideDays), true);
    public static readonly BindableProperty ShowWeekNumbersProperty = Prop<CalendarBase, bool>(nameof(ShowWeekNumbers), false, structure: true);
    public static readonly BindableProperty EventsProperty = Prop<CalendarBase, IReadOnlyDictionary<DateOnly, int>?>(nameof(Events), null);
    public static readonly BindableProperty CultureProperty = Prop<CalendarBase, CultureInfo?>(nameof(Culture), null, structure: true);
    public static readonly BindableProperty IsReadOnlyProperty = Prop<CalendarBase, bool>(nameof(IsReadOnly), false);
    public static readonly BindableProperty DensityProperty = Prop<CalendarBase, Density>(nameof(Density), Density.Comfortable, structure: true);
    public static readonly BindableProperty DisplayMonthProperty = Prop<CalendarBase, DateOnly?>(nameof(DisplayMonth), null, BindingMode.TwoWay,
        changed: (c, o, n) => c.OnDisplayMonthChanged(o, n));
    public static readonly BindableProperty IsInvalidProperty = Prop<CalendarBase, bool>(nameof(IsInvalid), false);
    public static readonly BindableProperty WeekNumberingProperty = Prop<CalendarBase, WeekNumbering>(nameof(WeekNumbering), WeekNumbering.Culture);

    public DateOnly? MinValue { get => (DateOnly?)GetValue(MinValueProperty); set => SetValue(MinValueProperty, value); }
    public DateOnly? MaxValue { get => (DateOnly?)GetValue(MaxValueProperty); set => SetValue(MaxValueProperty, value); }
    /// <summary>Days that exist but cannot be chosen: struck through, still focusable and announced.</summary>
    public Func<DateOnly, bool>? IsDateUnavailable { get => (Func<DateOnly, bool>?)GetValue(IsDateUnavailableProperty); set => SetValue(IsDateUnavailableProperty, value); }
    /// <summary>First day of the week, or null for the culture's.</summary>
    public DayOfWeek? FirstDayOfWeek { get => (DayOfWeek?)GetValue(FirstDayOfWeekProperty); set => SetValue(FirstDayOfWeekProperty, value); }
    /// <summary>Consecutive months side by side, 1 to 3.</summary>
    public int VisibleMonths { get => (int)GetValue(VisibleMonthsProperty); set => SetValue(VisibleMonthsProperty, value); }
    /// <summary>Shows the leading and trailing days of the neighbouring months in ink-faint.</summary>
    public bool ShowOutsideDays { get => (bool)GetValue(ShowOutsideDaysProperty); set => SetValue(ShowOutsideDaysProperty, value); }
    public bool ShowWeekNumbers { get => (bool)GetValue(ShowWeekNumbersProperty); set => SetValue(ShowWeekNumbersProperty, value); }
    /// <summary>Event count per day: up to three 4 px squares, then +.</summary>
    public IReadOnlyDictionary<DateOnly, int>? Events { get => (IReadOnlyDictionary<DateOnly, int>?)GetValue(EventsProperty); set => SetValue(EventsProperty, value); }
    /// <summary>Culture of names and first day of week, or null for the current culture.</summary>
    public CultureInfo? Culture { get => (CultureInfo?)GetValue(CultureProperty); set => SetValue(CultureProperty, value); }
    public bool IsReadOnly { get => (bool)GetValue(IsReadOnlyProperty); set => SetValue(IsReadOnlyProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }
    /// <summary>The first visible month (any day in it). Null shows the month of the value, or of today.</summary>
    public DateOnly? DisplayMonth { get => (DateOnly?)GetValue(DisplayMonthProperty); set => SetValue(DisplayMonthProperty, value); }
    public bool IsInvalid { get => (bool)GetValue(IsInvalidProperty); set => SetValue(IsInvalidProperty, value); }
    public WeekNumbering WeekNumbering { get => (WeekNumbering)GetValue(WeekNumberingProperty); set => SetValue(WeekNumberingProperty, value); }

    /// <summary>Source of today. Tests pass a fake provider.</summary>
    public TimeProvider TimeProvider
    {
        get => Engine.TimeProvider;
        set
        {
            Engine.TimeProvider = value;
            Refresh();
        }
    }

    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    enum Mode { Days, Months, Years }

    sealed class DayView
    {
        public required Cell Cell { get; init; }
        public required Box Fill { get; init; }
        public required TextBlock Number { get; init; }
        public required HorizontalStackLayout Markers { get; init; }
        public required TextBlock More { get; init; }
        public required Panel Today { get; init; }
        public required StrikeMark Strike { get; init; }
        public required Box StartEdge { get; init; }
        public required Box EndEdge { get; init; }
        public required FocusRing Ring { get; init; }
        public required Grid Root { get; init; }
        public DayCell Data { get; set; }
        public bool Visible { get; set; }
    }

    sealed record MonthBlock(TextBlock Label, Grid Weekdays, Box Rule, Panel Frame, Grid Grid, DayView[] Days, TextBlock[] Weeks);

    protected readonly CalendarEngine Engine = new();
    readonly TextBlock _title = new(Tokens.Text.DisplayM);
    readonly TextBlock _code = new(Tokens.Text.Meta, Tokens.Key.InkFaint) { VerticalOptions = LayoutOptions.End };
    readonly Cell _titleCell;
    readonly SquareButton _prev;
    readonly SquareButton _next;
    readonly ContentView _body = new();
    readonly HorizontalStackLayout _months = new() { Spacing = Tokens.Space.S24 };
    readonly Grid _picker = new() { ColumnSpacing = 1, RowSpacing = 1, Padding = 1 };
    readonly List<MonthBlock> _blocks = [];
    readonly List<(Cell Cell, Panel Frame, TextBlock Label)> _pickerCells = [];
    Mode _mode = Mode.Days;
    DateOnly _focus;
    DateOnly? _hover;
    bool _focusSet;

    protected CalendarBase()
    {
        _titleCell = new Cell(new HorizontalStackLayout { Spacing = Tokens.Space.S10, Children = { _title, _code } });
        _titleCell.Clicked += (_, _) => DrillUp();
        _prev = new SquareButton(SymbolKind.ChevronLeft, "Previous", () => Page(-1));
        _next = new SquareButton(SymbolKind.ChevronRight, "Next", () => Page(1));
        AutomationProperties.SetIsInAccessibleTree(_code, false);

        var header = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)], ColumnSpacing = Tokens.Space.S8 };
        header.Add(_titleCell, 0);
        header.Add(_prev, 1);
        header.Add(_next, 2);
        _titleCell.HorizontalOptions = LayoutOptions.Start;

        for (var i = 0; i < 12; i++)
        {
            var index = i;
            var label = new TextBlock(Tokens.Text.Label) { HorizontalTextAlignment = TextAlignment.Center };
            var frame = new Panel { StrokeThickness = 0, Content = label };
            var cell = new Cell(frame);
            cell.Interaction = _ => Refresh();
            cell.Clicked += (_, _) => PickerChosen(index);
            _picker.Add(cell, i % 4, i / 4);
            _pickerCells.Add((cell, frame, label));
        }
        for (var i = 0; i < 4; i++) _picker.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (var i = 0; i < 3; i++) _picker.RowDefinitions.Add(new RowDefinition(GridLength.Star));

        _body.Content = _months;
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S12, Children = { header, _body } };
        HorizontalOptions = LayoutOptions.Start;

        KeyInput.Attach(this, OnKey, focused =>
        {
            Refresh();
            if (!focused) FormBlurred?.Invoke(this, EventArgs.Empty);
        });
        Ready();
    }

    public abstract object? FormValue { get; set; }

    public bool FocusControl() => KeyInput.Focus(this);

    /// <summary>The selected day and the range to mark in the matrix.</summary>
    protected abstract (DateOnly? Single, DateRange? Range) Marks(DateOnly? hover);

    /// <summary>A selectable day was chosen by press, Enter or Space.</summary>
    protected abstract void Choose(DateOnly date);

    /// <summary>Escape: a range calendar cancels a range in progress.</summary>
    protected virtual bool Cancel() => false;

    /// <summary>The day keyboard focus starts on.</summary>
    protected abstract DateOnly? FocusSeed { get; }

    protected void RaiseValueChanged() => FormValueChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>Puts keyboard focus on a day and shows its month.</summary>
    public void FocusDate(DateOnly date)
    {
        _focus = Engine.Clamp(date);
        _focusSet = true;
        Reveal(_focus);
        Refresh();
    }

    DateOnly First => DisplayMonth is { } d ? new DateOnly(d.Year, d.Month, 1) : FirstOf(FocusSeed ?? Engine.Today);

    static DateOnly FirstOf(DateOnly d) => new(d.Year, d.Month, 1);

    int Months => Math.Clamp(VisibleMonths, 1, 3);

    void Reveal(DateOnly date)
    {
        var first = First;
        var last = first.AddMonths(Months - 1);
        if (date < first) DisplayMonth = FirstOf(date);
        else if (date >= last.AddMonths(1)) DisplayMonth = FirstOf(date).AddMonths(-(Months - 1));
    }

    void OnDisplayMonthChanged(DateOnly? old, DateOnly? now)
    {
        if (old is { } o && now is { } n && o.Year == n.Year && o.Month == n.Month) return;
        // Month change cross-fades over dur-state; instant under reduced motion.
        Motion.Run(_body, "se-month", 0, 1, Tokens.Trait.DurState, Easing.Linear, v => _body.Opacity = v);
    }

    void Page(int direction)
    {
        KeyInput.PointerUsed();
        DisplayMonth = _mode switch
        {
            Mode.Days => First.AddMonths(direction),
            Mode.Months => First.AddYears(direction),
            _ => First.AddYears(12 * direction),
        };
    }

    void DrillUp()
    {
        _mode = _mode switch { Mode.Days => Mode.Months, _ => Mode.Years };
        _body.Content = _mode == Mode.Days ? _months : _picker;
        Refresh();
    }

    void PickerChosen(int index)
    {
        var first = First;
        if (_mode == Mode.Months)
        {
            DisplayMonth = new DateOnly(first.Year, index + 1, 1);
            _mode = Mode.Days;
        }
        else
        {
            var year = YearPageStart(first.Year) + index;
            DisplayMonth = new DateOnly(Math.Clamp(year, 1, 9999), first.Month, 1);
            _mode = Mode.Months;
        }
        _body.Content = _mode == Mode.Days ? _months : _picker;
        Refresh();
    }

    static int YearPageStart(int year) => year - (year - 1) % 12;

    bool OnKey(KeyPress k)
    {
        if (_mode != Mode.Days)
        {
            if (k.Key != KeyName.Escape) return false;
            _mode = Mode.Days;
            _body.Content = _months;
            Refresh();
            return true;
        }
        if (!_focusSet)
        {
            _focus = Engine.Clamp(FocusSeed ?? Engine.Today);
            _focusSet = true;
        }
        var page = k.Shift ? (k.Key == KeyName.PageUp ? CalendarMove.PreviousYear : CalendarMove.NextYear)
                           : (k.Key == KeyName.PageUp ? CalendarMove.PreviousMonth : CalendarMove.NextMonth);
        CalendarMove? move = k.Key switch
        {
            KeyName.Left => CalendarMove.PreviousDay,
            KeyName.Right => CalendarMove.NextDay,
            KeyName.Up => CalendarMove.PreviousWeek,
            KeyName.Down => CalendarMove.NextWeek,
            KeyName.Home => CalendarMove.WeekStart,
            KeyName.End => CalendarMove.WeekEnd,
            KeyName.PageUp or KeyName.PageDown => page,
            _ => null,
        };
        if (move is { } m)
        {
            FocusDate(Engine.Move(_focus, m));
            return true;
        }
        switch (k.Key)
        {
            case KeyName.Enter or KeyName.Space:
                if (!IsReadOnly && Engine.IsSelectable(_focus)) Choose(_focus);
                Refresh();
                return true;
            case KeyName.Escape:
                var handled = Cancel();
                Refresh();
                return handled;
        }
        return false;
    }

    void Sync()
    {
        Engine.Culture = Culture ?? CultureInfo.CurrentCulture;
        Engine.FirstDayOfWeek = FirstDayOfWeek;
        Engine.MinValue = MinValue;
        Engine.MaxValue = MaxValue;
        Engine.IsDateUnavailable = IsDateUnavailable;
        Engine.WeekNumbering = WeekNumbering;
    }

    protected override void Rebuild()
    {
        Sync();
        _months.Clear();
        _blocks.Clear();
        var side = Density == Density.Compact ? Tokens.Dens.ControlCompact : Tokens.Dens.ControlComfortable;
        var names = Engine.WeekdayNames();
        var fullNames = Engine.WeekdayFullNames();
        var columns = ShowWeekNumbers ? 8 : 7;
        var offset = ShowWeekNumbers ? 1 : 0;

        for (var m = 0; m < Months; m++)
        {
            var label = new TextBlock(Tokens.Text.Label, Tokens.Key.InkMuted) { IsVisible = Months > 1 };
            var weekdays = new Grid { ColumnSpacing = 1, Padding = new Thickness(1, 0) };
            var grid = new Grid { ColumnSpacing = 1, RowSpacing = 1, Padding = 1 };
            for (var c = 0; c < columns; c++)
            {
                weekdays.ColumnDefinitions.Add(new ColumnDefinition(side));
                grid.ColumnDefinitions.Add(new ColumnDefinition(side));
            }
            for (var r = 0; r < 6; r++) grid.RowDefinitions.Add(new RowDefinition(side));
            for (var c = 0; c < 7; c++)
            {
                var name = new TextBlock(Tokens.Text.Meta, Tokens.Key.InkMuted, names[c]) { HorizontalTextAlignment = TextAlignment.Center };
                SemanticProperties.SetDescription(name, fullNames[c]);
                weekdays.Add(name, c + offset);
            }

            var weeks = new TextBlock[6];
            if (ShowWeekNumbers)
            {
                for (var r = 0; r < 6; r++)
                {
                    weeks[r] = new TextBlock(Tokens.Text.Meta, Tokens.Key.InkFaint) { HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Start, Padding = new Thickness(0, 6, 0, 0) };
                    grid.Add(weeks[r], 0, r);
                }
            }

            var days = new DayView[42];
            for (var i = 0; i < 42; i++)
            {
                var index = i;
                var fill = new Box(Tokens.Key.Bg);
                var number = new TextBlock(Tokens.Text.Value.At(12)) { HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start };
                var markers = new HorizontalStackLayout { Spacing = 2, HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.End, InputTransparent = true };
                var more = new TextBlock(Tokens.Text.Meta.At(10), Tokens.Key.AccentText, "+");
                var today = new Panel { StrokeInk = Tokens.Key.Line, Margin = 2, InputTransparent = true };
                var startEdge = new Box(Tokens.Key.AccentText) { WidthRequest = Tokens.Stroke.Indicator, HorizontalOptions = LayoutOptions.Start, InputTransparent = true };
                var endEdge = new Box(Tokens.Key.AccentText) { WidthRequest = Tokens.Stroke.Indicator, HorizontalOptions = LayoutOptions.End, InputTransparent = true };
                var strike = new StrikeMark();
                var ring = new FocusRing { IsInside = true };
                var root = new Grid { Children = { fill, today, number, markers, strike, startEdge, endEdge, ring } };
                var cell = new Cell(root);
                var block = m;
                cell.Interaction = c =>
                {
                    var view = _blocks[block].Days[index];
                    if (c.Hovered && view.Visible) _hover = view.Data.Date;
                    else if (!c.Hovered && _hover == view.Data.Date) _hover = null;
                    Refresh();
                };
                cell.Clicked += (_, _) =>
                {
                    var view = _blocks[block].Days[index];
                    if (!view.Visible) return;
                    KeyInput.PointerUsed();
                    if (!Platform.IsTouch) KeyInput.Focus(this);
                    _focus = view.Data.Date;
                    _focusSet = true;
                    if (!IsReadOnly && view.Data.IsSelectable) Choose(view.Data.Date);
                    Refresh();
                };
                grid.Add(cell, index % 7 + offset, index / 7);
                days[i] = new DayView
                {
                    Cell = cell, Fill = fill, Number = number, Markers = markers, More = more, Today = today,
                    Strike = strike, StartEdge = startEdge, EndEdge = endEdge, Ring = ring, Root = root,
                };
            }

            var frame = new Panel { StrokeThickness = 0, Content = grid };
            var rule = new Box(Tokens.Key.RuleFaint) { HeightRequest = Tokens.Stroke.Hairline };
            var stack = new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { label, weekdays, rule, frame } };
            _months.Add(stack);
            _blocks.Add(new MonthBlock(label, weekdays, rule, frame, grid, days, weeks));
        }
    }

    protected override void Restyle()
    {
        var p = Palette;
        Sync();
        var compact = Density == Density.Compact;
        var first = First;
        var keyFocus = KeyInput.HasFocus(this) && _mode == Mode.Days;
        var marks = Marks(_hover ?? (keyFocus ? _focus : null));

        _title.Type = DateStyle.Numerals(compact ? 22 : 26);
        _prev.Side = _next.Side = compact ? Tokens.Dens.ControlCompact : 32;
        _code.Type = DateStyle.Weekday(p);

        switch (_mode)
        {
            case Mode.Days:
                var last = first.AddMonths(Months - 1);
                _title.Text = Months == 1 ? Engine.MonthName(first.Month)
                    : $"{Engine.MonthShortName(first.Month)} — {Engine.MonthShortName(last.Month)}";
                _code.Text = $"{first.Year:0000} · {first.Month:00}";
                break;
            case Mode.Months:
                _title.Text = first.Year.ToString("0000", CultureInfo.InvariantCulture);
                _code.Text = "";
                break;
            default:
                var start = YearPageStart(first.Year);
                _title.Text = $"{start} — {start + 11}";
                _code.Text = "";
                break;
        }
        SemanticProperties.SetDescription(_titleCell, _mode == Mode.Days ? $"{Engine.MonthName(first.Month)} {first.Year}" : _title.Text);
        SemanticProperties.SetHeadingLevel(_titleCell, SemanticHeadingLevel.Level2);
        _title.Ink = IsEnabled ? Tokens.Key.Ink : Tokens.Key.InkFaint;

        if (_mode == Mode.Days) RenderDays(p, first, marks, keyFocus, compact);
        else RenderPicker(p, first);
    }

    void RenderDays(Palette p, DateOnly first, (DateOnly? Single, DateRange? Range) marks, bool keyFocus, bool compact)
    {
        var inset = compact ? 3 : 6;
        for (var b = 0; b < _blocks.Count; b++)
        {
            var block = _blocks[b];
            var month = first.AddMonths(b);
            block.Label.Text = Engine.MonthName(month.Month);
            block.Label.Type = Tokens.Trait.FieldLabel(p);
            block.Grid.BackgroundColor = p.RuleFaint;
            block.Frame.StrokeThickness = IsInvalid ? Tokens.Stroke.Hairline : 0;
            block.Frame.StrokeInk = IsInvalid ? Tokens.Trait.ErrorBorder(p) : null;
            foreach (var child in block.Weekdays.Children)
                if (child is TextBlock name) name.Type = DateStyle.Weekday(p);

            var cells = Engine.BuildMonth(month.Year, month.Month, marks.Single, marks.Range, Events);
            for (var w = 0; w < 6 && block.Weeks[0] is not null; w++)
                block.Weeks[w].Text = cells[w * 7].WeekNumber.ToString("00", CultureInfo.InvariantCulture);

            for (var i = 0; i < 42; i++)
            {
                var view = block.Days[i];
                var d = cells[i];
                view.Data = d;
                // With several months, outside days belong to the neighbour block: show them only in single-month view.
                var visible = !d.IsOutsideMonth || (ShowOutsideDays && Months == 1);
                view.Visible = visible;
                var interactive = visible && IsEnabled && !d.IsOutOfRange;
                var hovered = view.Cell.Hovered && interactive && d.IsSelectable && !IsReadOnly;
                var selected = d.IsSelected && visible;
                var faint = !IsEnabled || d.IsOutsideMonth || d.IsOutOfRange || d.IsUnavailable;

                view.Number.IsVisible = visible;
                view.Number.Text = d.DayText;
                view.Number.Margin = new Thickness(inset, inset - 1, 0, 0);
                view.Number.Type = Tokens.Text.Value.At(compact ? 11 : 12) with { LineHeight = 1 };
                view.Fill.Ink = !visible ? Tokens.Key.Bg
                    : selected && IsEnabled ? Tokens.Trait.SelectedBg(p)
                    : d.IsRangeMiddle && IsEnabled ? Tokens.Key.AccentDim
                    : hovered ? Tokens.Key.Elevated : Tokens.Key.Bg;
                view.Number.Ink = selected && IsEnabled ? Tokens.Trait.SelectedFg(p) : faint ? Tokens.Key.InkFaint : Tokens.Key.Ink;
                view.Today.IsVisible = visible && d.IsToday && !selected;
                view.Strike.IsVisible = visible && d.IsUnavailable && !d.IsOutOfRange;
                view.StartEdge.IsVisible = visible && d.IsRangeStart && IsEnabled;
                view.EndEdge.IsVisible = visible && d.IsRangeEnd && IsEnabled;

                view.Markers.Clear();
                if (visible && d.EventCount > 0 && !compact)
                {
                    for (var e = 0; e < Math.Min(3, d.EventCount); e++)
                        view.Markers.Add(new Box(selected ? Tokens.Trait.SelectedFg(p) : Tokens.Key.AccentText) { WidthRequest = 4, HeightRequest = 4, VerticalOptions = LayoutOptions.Center });
                    if (d.EventCount > 3) view.Markers.Add(view.More);
                    view.More.Ink = selected ? Tokens.Trait.SelectedFg(p) : Tokens.Key.AccentText;
                    view.Markers.Margin = new Thickness(inset, 0, 0, inset - 2);
                }

                view.Ring.Update(keyFocus && visible && d.Date == _focus);
                view.Cell.InputTransparent = !interactive;
                AutomationProperties.SetIsInAccessibleTree(view.Cell, visible);
                if (visible)
                {
                    var hints = new List<string>();
                    if (d.IsToday) hints.Add("today");
                    if (selected) hints.Add(d.IsRangeStart && !d.IsRangeEnd ? "range start" : d.IsRangeEnd && !d.IsRangeStart ? "range end" : "selected");
                    if (d.IsRangeMiddle) hints.Add("in range");
                    if (d.IsUnavailable) hints.Add("unavailable");
                    if (d.IsOutOfRange) hints.Add("not available");
                    if (d.EventCount > 0) hints.Add($"{d.EventCount} events");
                    SemanticProperties.SetDescription(view.Cell, Engine.Spoken(d.Date));
                    SemanticProperties.SetHint(view.Cell, string.Join(", ", hints));
                }
            }
        }
    }

    void RenderPicker(Palette p, DateOnly first)
    {
        var side = Density == Density.Compact ? Tokens.Dens.ControlCompact : Tokens.Dens.ControlComfortable;
        _picker.BackgroundColor = p.RuleFaint;
        var start = YearPageStart(first.Year);
        for (var i = 0; i < 12; i++)
        {
            var (cell, frame, label) = _pickerCells[i];
            var months = _mode == Mode.Months;
            var year = start + i;
            var current = months ? i + 1 == first.Month : year == first.Year;
            label.Text = months ? Engine.MonthShortName(i + 1) : year.ToString(CultureInfo.InvariantCulture);
            label.Type = Tokens.Trait.FieldLabel(p);
            frame.HeightRequest = side * 1.25;
            frame.WidthRequest = side * 7 / 4 + 1;
            frame.FillInk = current ? Tokens.Trait.SelectedBg(p) : cell.Hovered ? Tokens.Key.Elevated : Tokens.Key.Bg;
            label.Ink = current ? Tokens.Trait.SelectedFg(p) : Tokens.Key.Ink;
            SemanticProperties.SetDescription(cell, months ? Engine.MonthName(i + 1) : label.Text);
            SemanticProperties.SetHint(cell, current ? "Selected" : "");
        }
    }
}

/// <summary>Calendar picks one day (prefab §1). Selected takes the selected-bg trait.</summary>
public class Calendar : CalendarBase
{
    public static readonly BindableProperty ValueProperty = Prop<Calendar, DateOnly?>(nameof(Value), null, BindingMode.TwoWay,
        changed: (c, _, n) =>
        {
            c.ValueChanged?.Invoke(c, n);
            if (c.ValueChangedCommand?.CanExecute(n) == true) c.ValueChangedCommand.Execute(n);
            c.RaiseValueChanged();
        });
    public static readonly BindableProperty ValueChangedCommandProperty = Prop<Calendar, ICommand?>(nameof(ValueChangedCommand), null);

    public DateOnly? Value { get => (DateOnly?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    /// <summary>Runs with the new value after each change.</summary>
    public ICommand? ValueChangedCommand { get => (ICommand?)GetValue(ValueChangedCommandProperty); set => SetValue(ValueChangedCommandProperty, value); }

    public event EventHandler<DateOnly?>? ValueChanged;

    public override object? FormValue { get => Value; set => Value = value as DateOnly?; }

    protected override DateOnly? FocusSeed => Value;

    protected override (DateOnly? Single, DateRange? Range) Marks(DateOnly? hover) => (Value, null);

    protected override void Choose(DateOnly date) => Value = date;
}

/// <summary>
/// RangeCalendar picks a start and an end day. The first press anchors; hover or focus shows the tentative range;
/// the second press completes it. Esc drops a range in progress.
/// </summary>
public class RangeCalendar : CalendarBase
{
    public static readonly BindableProperty ValueProperty = Prop<RangeCalendar, DateRange?>(nameof(Value), null, BindingMode.TwoWay,
        changed: (c, _, n) =>
        {
            if (c._selection.Committed != n) c._selection.Set(n);
            c.ValueChanged?.Invoke(c, n);
            if (c.ValueChangedCommand?.CanExecute(n) == true) c.ValueChangedCommand.Execute(n);
            c.RaiseValueChanged();
        });
    public static readonly BindableProperty AllowsNonContiguousRangesProperty = Prop<RangeCalendar, bool>(nameof(AllowsNonContiguousRanges), false);
    public static readonly BindableProperty ValueChangedCommandProperty = Prop<RangeCalendar, ICommand?>(nameof(ValueChangedCommand), null);

    public DateRange? Value { get => (DateRange?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    /// <summary>When false, a range with an unavailable day inside is refused and the first day stays anchored.</summary>
    public bool AllowsNonContiguousRanges { get => (bool)GetValue(AllowsNonContiguousRangesProperty); set => SetValue(AllowsNonContiguousRangesProperty, value); }
    public ICommand? ValueChangedCommand { get => (ICommand?)GetValue(ValueChangedCommandProperty); set => SetValue(ValueChangedCommandProperty, value); }

    public event EventHandler<DateRange?>? ValueChanged;
    /// <summary>The first day of a new range was chosen.</summary>
    public event EventHandler<DateOnly>? Anchored;

    readonly RangeSelection _selection = new();

    public override object? FormValue { get => Value; set => Value = value as DateRange?; }

    /// <summary>True while the first day is chosen and the second is awaited.</summary>
    public bool IsAnchored => _selection.IsAnchored;

    protected override DateOnly? FocusSeed => Value?.Start;

    protected override (DateOnly? Single, DateRange? Range) Marks(DateOnly? hover) =>
        _selection.IsAnchored ? (null, _selection.Tentative(hover)) : (null, Value);

    protected override void Choose(DateOnly date)
    {
        switch (_selection.Select(date, Engine, AllowsNonContiguousRanges))
        {
            case RangeStep.Anchored:
                Anchored?.Invoke(this, date);
                break;
            case RangeStep.Completed:
                Value = _selection.Committed;
                break;
            case RangeStep.Rejected:
                SemanticScreenReader.Default.Announce("Range includes an unavailable day");
                break;
        }
        Refresh();
    }

    protected override bool Cancel()
    {
        if (!_selection.IsAnchored) return false;
        _selection.Cancel();
        return true;
    }
}
