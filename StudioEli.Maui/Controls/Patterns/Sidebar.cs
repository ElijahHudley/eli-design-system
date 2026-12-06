// Depends on: Controls/Kit.cs, Controls/Patterns/NavItem.cs, Controls/Display/Badge.cs.
namespace StudioEli;

/// <summary>
/// Sidebar is the desktop navigation rail (P05): a header slot for the consumer's mark, 40 px items with an index code,
/// label and count, one level of children under the selected item, and a footer slot (settings, the signed-in person).
/// 198 wide in Extremo, 240 in STUDIO ELI families, 64 in rail mode where only codes or icons show.
/// The selected item: Extremo fills accent with a 4 px ink edge; STUDIO ELI fills elevated with a 2 px accent edge.
/// </summary>
public class Sidebar : ThemedView
{
    public static readonly BindableProperty ItemsProperty = Prop<Sidebar, IList<NavItem>?>(nameof(Items), null, structure: true);
    public static readonly BindableProperty SelectedItemProperty = Prop<Sidebar, NavItem?>(nameof(SelectedItem), null, BindingMode.TwoWay, structure: true,
        changed: (s, _, n) => s.SelectionChanged?.Invoke(s, n));
    public static readonly BindableProperty IsRailProperty = Prop<Sidebar, bool>(nameof(IsRail), false, structure: true);
    public static readonly BindableProperty IsEmbeddedProperty = Prop<Sidebar, bool>(nameof(IsEmbedded), false);
    public static readonly BindableProperty HeaderProperty = Prop<Sidebar, View?>(nameof(Header), null, structure: true);
    public static readonly BindableProperty FooterProperty = Prop<Sidebar, View?>(nameof(Footer), null, structure: true);

    public IList<NavItem>? Items { get => (IList<NavItem>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public NavItem? SelectedItem { get => (NavItem?)GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    /// <summary>The 64 px rail: codes or icons only; labels are spoken, not shown.</summary>
    public bool IsRail { get => (bool)GetValue(IsRailProperty); set => SetValue(IsRailProperty, value); }
    /// <summary>Inside a Drawer or panel: fills its container's width, on the container's ground, without the end rule.</summary>
    public bool IsEmbedded { get => (bool)GetValue(IsEmbeddedProperty); set => SetValue(IsEmbeddedProperty, value); }
    /// <summary>The consumer's mark and product name. The sidebar has no logo of its own.</summary>
    public View? Header { get => (View?)GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    public View? Footer { get => (View?)GetValue(FooterProperty); set => SetValue(FooterProperty, value); }

    public event EventHandler<NavItem?>? SelectionChanged;

    readonly ContentView _header = new() { Padding = Tokens.Space.S12 };
    readonly VerticalStackLayout _items = new() { Padding = new Thickness(0, Tokens.Space.S8) };
    readonly ContentView _footer = new();
    readonly Box _headerRule = Box.HRule(), _footerRule = Box.HRule();
    readonly Box _edge = Box.VRule();
    readonly Box _ground = new(Tokens.Key.Chrome);

    public Sidebar()
    {
        var grid = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)] };
        grid.Add(_header, 0, 0);
        grid.Add(_headerRule, 0, 1);
        grid.Add(new ScrollView { Content = _items }, 0, 2);
        grid.Add(_footerRule, 0, 3);
        grid.Add(_footer, 0, 4);
        var root = new Grid { Children = { _ground, grid } };
        _edge.HorizontalOptions = LayoutOptions.End;
        root.Add(_edge);
        Content = root;
        HorizontalOptions = LayoutOptions.Start;
        Ready();
    }

    protected override void Rebuild()
    {
        _header.Content = Header;
        _header.IsVisible = _headerRule.IsVisible = Header is not null;
        _footer.Content = Footer;
        _footer.IsVisible = _footerRule.IsVisible = Footer is not null;
        _items.Clear();
        foreach (var item in Items ?? [])
        {
            _items.Add(Item(item, child: false));
            var open = item.Children is { Count: > 0 } kids && !IsRail && (Equals(item, SelectedItem) || kids.Contains(SelectedItem!));
            if (!open) continue;
            var group = new VerticalStackLayout { Padding = new Thickness(0, Tokens.Space.S4) };
            foreach (var child in item.Children!) group.Add(Item(child, child: true));
            _items.Add(group);
        }
    }

    Cell Item(NavItem item, bool child)
    {
        var selected = Equals(item, SelectedItem);
        var parentOfSelected = item.Children?.Contains(SelectedItem!) == true;
        var code = new TextBlock(Tokens.Text.Meta, Tokens.Key.InkFaint, item.Code) { VerticalOptions = LayoutOptions.Center, WidthRequest = IsRail ? -1 : 20 };
        var label = new TextBlock(Tokens.Text.Label, null, item.Label) { VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
        var icon = item.Icon is { } kind ? new Icon(kind, Tokens.Sizes.IconM, Tokens.Key.InkMuted) : null;
        var marker = DisplayParts.Square(Tokens.Key.Accent, 4);
        var badge = new Badge { Count = item.Count, Kind = BadgeKind.Outline, Tone = item.IsAlert ? BadgeTone.Error : BadgeTone.Accent };
        var fill = new Box(null);
        var edge = new Box(null) { HorizontalOptions = LayoutOptions.Start };

        var row = new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
            ColumnSpacing = Tokens.Space.S8,
            Padding = new Thickness(child ? Tokens.Space.S30 : Tokens.Space.S12, 0, Tokens.Space.S12, 0),
        };
        if (IsRail)
        {
            row.ColumnDefinitions = [new(GridLength.Star)];
            row.Padding = 0;
            View glyph = icon is not null ? icon : code;
            glyph.HorizontalOptions = LayoutOptions.Center;
            row.Add(glyph, 0);
        }
        else
        {
            row.Add(child ? marker : (View?)icon ?? code, 0);
            row.Add(label, 1);
            row.Add(badge, 2);
        }
        var body = new Grid { HeightRequest = child ? 30 : 40, Children = { fill, row, edge } };
        var cell = new Cell(body, c =>
        {
            var p = Themed.GetPalette(c);
            var hot = selected && !child;
            var ex = p.IsExtremo;
            fill.Ink = hot ? (ex ? Tokens.Key.Accent : Tokens.Key.Elevated) : c.Hovered ? Tokens.Key.Surface : null;
            fill.IsVisible = fill.Ink is not null;
            edge.Ink = hot ? (ex ? Tokens.Key.Ink : Tokens.Key.Accent) : null;
            edge.WidthRequest = ex ? 4 : Tokens.Stroke.Indicator;
            edge.IsVisible = hot;
            var on = hot && ex ? Tokens.Key.OnAccent : null;
            label.Ink = on ?? (selected || parentOfSelected ? Tokens.Key.Ink : Tokens.Key.InkMuted);
            label.Type = selected || parentOfSelected ? Tokens.Text.Label with { Weight = 700 } : Tokens.Text.Label;
            code.Ink = on ?? (selected ? Tokens.Key.AccentText : Tokens.Key.InkFaint);
            if (icon is not null) icon.Ink = on ?? (selected ? Tokens.Key.Ink : Tokens.Key.InkMuted);
            marker.IsVisible = child && selected;
        });
        cell.Interaction = c => c.Styler?.Invoke(c);
        cell.Clicked += (_, _) => SelectedItem = item;
        SemanticProperties.SetDescription(cell, item.Count > 0 ? $"{item.Label}, {item.Count}" : item.Label);
        SemanticProperties.SetHint(cell, selected ? "Current" : "");
        return cell;
    }

    protected override void Restyle()
    {
        var p = Palette;
        _ground.IsVisible = _edge.IsVisible = !IsEmbedded;
        if (IsEmbedded) HorizontalOptions = LayoutOptions.Fill;
        WidthRequest = IsEmbedded ? -1 : IsRail ? Tokens.Sizes.Rail : p.IsExtremo ? Tokens.Sizes.Sidebar : Tokens.Measure.SidebarSe;
    }
}
