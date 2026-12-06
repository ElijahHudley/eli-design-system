// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>One bookable session type.</summary>
public sealed record SessionOption(string Title, string? Price = null);

/// <summary>
/// SessionPicker books a sitting (T17, M06): a single-choice list of session types (the chosen one fills accent) and a
/// scrolling strip of days, each a framed square with the weekday over the date (the chosen one fills ink). Each part
/// has a numbered tracked heading (01 · SESSION TYPE, 02 · PREFERRED DATE) and the range of the days on the end.
/// </summary>
public class SessionPicker : ThemedView
{
    public static readonly BindableProperty OptionsProperty = Prop<SessionPicker, IList<SessionOption>?>(nameof(Options), null, structure: true);
    public static readonly BindableProperty SelectedOptionProperty = Prop<SessionPicker, SessionOption?>(nameof(SelectedOption), null, BindingMode.TwoWay,
        changed: (s, _, n) => s.OptionChanged?.Invoke(s, n));
    public static readonly BindableProperty DaysProperty = Prop<SessionPicker, IList<DateTime>?>(nameof(Days), null, structure: true);
    public static readonly BindableProperty SelectedDayProperty = Prop<SessionPicker, DateTime?>(nameof(SelectedDay), null, BindingMode.TwoWay,
        changed: (s, _, n) => s.DayChanged?.Invoke(s, n));
    public static readonly BindableProperty OptionsTitleProperty = Prop<SessionPicker, string>(nameof(OptionsTitle), "01 · Session type");
    public static readonly BindableProperty DaysTitleProperty = Prop<SessionPicker, string>(nameof(DaysTitle), "02 · Preferred date");

    public IList<SessionOption>? Options { get => (IList<SessionOption>?)GetValue(OptionsProperty); set => SetValue(OptionsProperty, value); }
    public SessionOption? SelectedOption { get => (SessionOption?)GetValue(SelectedOptionProperty); set => SetValue(SelectedOptionProperty, value); }
    /// <summary>The bookable days, in order. Only the date part is used.</summary>
    public IList<DateTime>? Days { get => (IList<DateTime>?)GetValue(DaysProperty); set => SetValue(DaysProperty, value); }
    public DateTime? SelectedDay { get => (DateTime?)GetValue(SelectedDayProperty); set => SetValue(SelectedDayProperty, value); }
    public string OptionsTitle { get => (string)GetValue(OptionsTitleProperty); set => SetValue(OptionsTitleProperty, value); }
    public string DaysTitle { get => (string)GetValue(DaysTitleProperty); set => SetValue(DaysTitleProperty, value); }

    public event EventHandler<SessionOption?>? OptionChanged;
    public event EventHandler<DateTime?>? DayChanged;

    readonly TextBlock _optionsTitle = new(Tokens.Text.Label, Tokens.Key.InkMuted);
    readonly TextBlock _daysTitle = new(Tokens.Text.Label, Tokens.Key.InkMuted);
    readonly TextBlock _range = new(Tokens.Text.Label, Tokens.Key.InkMuted) { HorizontalOptions = LayoutOptions.End };
    readonly VerticalStackLayout _options = new() { Spacing = Tokens.Space.S8 };
    readonly HorizontalStackLayout _days = new() { Spacing = Tokens.Space.S8 };
    readonly List<Cell> _cells = [];

    public SessionPicker()
    {
        var daysHead = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)] };
        daysHead.Add(_daysTitle, 0);
        daysHead.Add(_range, 1);
        SemanticProperties.SetHeadingLevel(_optionsTitle, SemanticHeadingLevel.Level3);
        SemanticProperties.SetHeadingLevel(_daysTitle, SemanticHeadingLevel.Level3);
        Content = new VerticalStackLayout
        {
            Spacing = Tokens.Space.S16,
            Children =
            {
                _optionsTitle, _options, daysHead,
                new ScrollView { Orientation = ScrollOrientation.Horizontal, HorizontalScrollBarVisibility = ScrollBarVisibility.Never, Content = _days },
            },
        };
        Ready();
    }

    protected override void Rebuild()
    {
        _options.Clear();
        _days.Clear();
        _cells.Clear();
        foreach (var option in Options ?? [])
        {
            var title = new TextBlock(Tokens.Text.Button, null, option.Title) { VerticalOptions = LayoutOptions.Center };
            var price = new TextBlock(Tokens.Text.Value, null, option.Price) { HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Center };
            var row = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], Padding = new Thickness(Tokens.Space.S16, 0), HeightRequest = 52 };
            row.Add(title, 0);
            row.Add(price, 1);
            var plate = new Panel { Content = row };
            var cell = new Cell(plate, c =>
            {
                var on = Equals(option, SelectedOption);
                plate.FillInk = on ? Tokens.Key.Accent : c.Hovered ? Tokens.Key.Surface : null;
                plate.StrokeInk = on ? Tokens.Key.Accent : Tokens.Key.Rule;
                title.Ink = price.Ink = on ? Tokens.Key.OnAccent : Tokens.Key.Ink;
                SemanticProperties.SetHint(c, on ? "Selected" : "");
            });
            cell.Interaction = c => c.Press(plate);
            cell.Clicked += (_, _) => SelectedOption = option;
            SemanticProperties.SetDescription(cell, option.Price is null ? option.Title : $"{option.Title}, {option.Price}");
            _options.Add(cell);
            _cells.Add(cell);
        }
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        foreach (var day in Days ?? [])
        {
            var weekday = new TextBlock(Tokens.Text.Label, null, day.ToString("ddd", culture)) { HorizontalOptions = LayoutOptions.Center };
            var date = new TextBlock(Tokens.Text.DisplayL, null, day.ToString("dd", culture)) { HorizontalOptions = LayoutOptions.Center };
            var plate = new Panel
            {
                WidthRequest = 60,
                HeightRequest = 74,
                StrokeInk = Tokens.Key.Ink,
                Content = new VerticalStackLayout { Spacing = Tokens.Space.S4, VerticalOptions = LayoutOptions.Center, Children = { weekday, date } },
            };
            var cell = new Cell(plate, c =>
            {
                var on = SelectedDay?.Date == day.Date;
                plate.FillInk = on ? Tokens.Key.Ink : c.Hovered ? Tokens.Key.Surface : null;
                weekday.Ink = date.Ink = on ? Tokens.Key.Bg : Tokens.Key.Ink;
                SemanticProperties.SetHint(c, on ? "Selected" : "");
            });
            cell.Interaction = c => c.Press(plate);
            cell.Clicked += (_, _) => SelectedDay = day.Date;
            SemanticProperties.SetDescription(cell, day.ToString("D", culture));
            _days.Add(cell);
            _cells.Add(cell);
        }
    }

    protected override void Restyle()
    {
        _optionsTitle.Text = OptionsTitle;
        _optionsTitle.IsVisible = Options is { Count: > 0 };
        _daysTitle.Text = DaysTitle;
        var days = Days ?? [];
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        _range.Text = days.Count == 0 ? "" : days[0].Month == days[^1].Month ? days[0].ToString("MMM", culture) : $"{days[0].ToString("MMM", culture)} — {days[^1].ToString("MMM", culture)}";
        foreach (var cell in _cells) cell.Styler?.Invoke(cell);
    }
}
