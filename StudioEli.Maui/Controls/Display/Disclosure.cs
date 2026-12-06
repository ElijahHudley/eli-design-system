// Depends on: Controls/Kit.cs.
namespace StudioEli;

/// <summary>
/// Disclosure shows and hides one section under a tracked header (K31). The triangle turns from end to down;
/// a hairline rule closes the section. Reports expanded or collapsed to assistive technology.
/// </summary>
public class Disclosure : ThemedView
{
    public static readonly BindableProperty TitleProperty = Prop<Disclosure, string?>(nameof(Title), null);
    public static readonly BindableProperty MetaProperty = Prop<Disclosure, string?>(nameof(Meta), null);
    public static readonly BindableProperty IsExpandedProperty = Prop<Disclosure, bool>(nameof(IsExpanded), false, BindingMode.TwoWay,
        changed: (d, _, n) => d.ExpandedChanged?.Invoke(d, n));
    public static readonly BindableProperty ChildProperty = Prop<Disclosure, View?>(nameof(Child), null, structure: true);

    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>A count or state on the right of the header: 4 FILES.</summary>
    public string? Meta { get => (string?)GetValue(MetaProperty); set => SetValue(MetaProperty, value); }
    public bool IsExpanded { get => (bool)GetValue(IsExpandedProperty); set => SetValue(IsExpandedProperty, value); }
    public View? Child { get => (View?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }

    public event EventHandler<bool>? ExpandedChanged;

    readonly TriangleMark _mark = new(7);
    readonly TextBlock _title = new(Tokens.Text.Section);
    readonly TextBlock _meta = new(Tokens.Text.Meta, Tokens.Key.InkMuted) { HorizontalOptions = LayoutOptions.End };
    readonly Cell _header;
    readonly ContentView _body = new() { Padding = new Thickness(0, 0, 0, Tokens.Space.S16) };

    public Disclosure()
    {
        var row = new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
            ColumnSpacing = Tokens.Space.S10,
            Padding = new Thickness(0, Tokens.Space.S12),
        };
        row.Add(_mark, 0);
        row.Add(_title, 1);
        row.Add(_meta, 2);
        _header = new Cell(row, c => _title.Ink = !c.IsEnabled ? Tokens.Key.InkFaint : c.Hovered ? Tokens.Key.AccentText : Tokens.Key.Ink);
        _header.Interaction = c => c.Press(row);
        _header.Clicked += (_, _) => IsExpanded = !IsExpanded;
        if (Platform.IsTouch) _header.MinimumHeightRequest = Tokens.Sizes.Touch;
        Content = new VerticalStackLayout { Children = { _header, _body, Box.HRule() } };
        Ready();
    }

    protected override void Rebuild() => _body.Content = Child;

    protected override void Restyle()
    {
        _title.Text = Title;
        _meta.Text = Meta;
        _meta.IsVisible = !string.IsNullOrEmpty(Meta);
        _mark.Direction = IsExpanded ? MarkDirection.Down : MarkDirection.End;
        _mark.Ink = IsExpanded ? Tokens.Key.AccentText : Tokens.Key.InkMuted;
        _body.IsVisible = IsExpanded;
        SemanticProperties.SetDescription(_header, Title ?? "");
        SemanticProperties.SetHint(_header, IsExpanded ? "Expanded" : "Collapsed");
    }
}

/// <summary>
/// Accordion stacks disclosures under one top rule (K31). With AllowsMultiple off, opening one closes the others.
/// </summary>
public class Accordion : ThemedView
{
    public static readonly BindableProperty SectionsProperty = Prop<Accordion, IList<Disclosure>?>(nameof(Sections), null, structure: true);
    public static readonly BindableProperty AllowsMultipleProperty = Prop<Accordion, bool>(nameof(AllowsMultiple), false);

    public IList<Disclosure>? Sections { get => (IList<Disclosure>?)GetValue(SectionsProperty); set => SetValue(SectionsProperty, value); }
    public bool AllowsMultiple { get => (bool)GetValue(AllowsMultipleProperty); set => SetValue(AllowsMultipleProperty, value); }

    readonly VerticalStackLayout _stack = [];
    readonly List<Disclosure> _wired = [];

    public Accordion()
    {
        Content = new VerticalStackLayout { Children = { Box.HRule(), _stack } };
        Ready();
    }

    protected override void Rebuild()
    {
        foreach (var d in _wired) d.ExpandedChanged -= OnExpanded;
        _wired.Clear();
        _stack.Clear();
        foreach (var d in Sections ?? [])
        {
            d.ExpandedChanged += OnExpanded;
            _wired.Add(d);
            _stack.Add(d);
        }
    }

    void OnExpanded(object? sender, bool expanded)
    {
        if (!expanded || AllowsMultiple) return;
        foreach (var d in _wired)
            if (!ReferenceEquals(d, sender)) d.IsExpanded = false;
    }

    protected override void Restyle() { }
}
