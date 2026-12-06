// Depends on: Controls/Kit.cs.
namespace StudioEli;

/// <summary>
/// Pagination moves through pages of results (K35): previous and next squares around a position code (03 / 12)
/// and, when there is room, the page numbers with the current one on accent. 1-based.
/// </summary>
public class Pagination : ThemedView
{
    public static readonly BindableProperty PageProperty = Prop<Pagination, int>(nameof(Page), 1, BindingMode.TwoWay, structure: true,
        changed: (p, _, n) => p.PageChanged?.Invoke(p, n));
    public static readonly BindableProperty PageCountProperty = Prop<Pagination, int>(nameof(PageCount), 1, structure: true);
    public static readonly BindableProperty ShowsNumbersProperty = Prop<Pagination, bool>(nameof(ShowsNumbers), true, structure: true);

    public int Page { get => (int)GetValue(PageProperty); set => SetValue(PageProperty, Math.Clamp(value, 1, Math.Max(1, PageCount))); }
    public int PageCount { get => (int)GetValue(PageCountProperty); set => SetValue(PageCountProperty, value); }
    /// <summary>Page numbers between the arrows. Off for the compact form: arrows and the position code only.</summary>
    public bool ShowsNumbers { get => (bool)GetValue(ShowsNumbersProperty); set => SetValue(ShowsNumbersProperty, value); }

    public event EventHandler<int>? PageChanged;

    readonly HorizontalStackLayout _row = new() { Spacing = Tokens.Space.S4 };
    readonly Cell _prev, _next;
    readonly TextBlock _code = new(Tokens.Text.Label, Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.Center, Margin = new Thickness(Tokens.Space.S8, 0) };

    public Pagination()
    {
        _prev = DisplayParts.IconSquare(IconKind.Chevl, 32, "Previous page", () => Page--);
        _next = DisplayParts.IconSquare(IconKind.Chevl, 32, "Next page", () => Page++, rotation: 180);
        Content = _row;
        HorizontalOptions = LayoutOptions.Start;
        Ready();
    }

    protected override void Rebuild()
    {
        _row.Clear();
        _row.Add(_prev);
        var count = Math.Max(1, PageCount);
        if (ShowsNumbers)
        {
            foreach (var n in PageWindow(Page, count))
            {
                if (n < 0)
                {
                    _row.Add(DisplayParts.Decorative(new TextBlock(Tokens.Text.Label, Tokens.Key.InkFaint, "…") { VerticalOptions = LayoutOptions.Center, WidthRequest = 20, HorizontalTextAlignment = TextAlignment.Center }));
                    continue;
                }
                _row.Add(Number(n));
            }
        }
        _row.Add(_code);
        _row.Add(_next);
    }

    /// <summary>First, last, and the pages around the current one; -1 marks a gap.</summary>
    static IEnumerable<int> PageWindow(int page, int count)
    {
        if (count <= 7)
        {
            for (var i = 1; i <= count; i++) yield return i;
            yield break;
        }
        var from = Math.Max(2, page - 1);
        var to = Math.Min(count - 1, page + 1);
        yield return 1;
        if (from > 2) yield return -1;
        for (var i = from; i <= to; i++) yield return i;
        if (to < count - 1) yield return -1;
        yield return count;
    }

    Cell Number(int n)
    {
        var current = n == Page;
        var label = new TextBlock(Tokens.Text.Label.Tracked(.04), null, n.ToString("00", System.Globalization.CultureInfo.InvariantCulture))
        {
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
        };
        var plate = new Panel { WidthRequest = 32, HeightRequest = 32, Content = label };
        var cell = new Cell(plate, c =>
        {
            plate.FillInk = current ? Tokens.Key.Accent : c.Hovered ? Tokens.Key.Surface : null;
            plate.StrokeInk = current ? Tokens.Key.Accent : Tokens.Key.Rule;
            label.Ink = current ? Tokens.Key.OnAccent : Tokens.Key.InkMuted;
        });
        cell.Interaction = c => c.Press(plate);
        cell.Clicked += (_, _) => Page = n;
        SemanticProperties.SetDescription(cell, $"Page {n}");
        if (current) SemanticProperties.SetHint(cell, "Current page");
        if (Platform.IsTouch) cell.MinimumWidthRequest = cell.MinimumHeightRequest = Tokens.Sizes.Touch;
        return cell;
    }

    protected override void Restyle()
    {
        var count = Math.Max(1, PageCount);
        _code.Text = $"{Page:00} / {count:00}";
        _prev.IsEnabled = Page > 1;
        _next.IsEnabled = Page < count;
        SemanticProperties.SetDescription(_code, $"Page {Page} of {count}");
    }
}
