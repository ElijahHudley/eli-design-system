// Depends on: Controls/Actions.cs (Button), Controls/Display/KeyValueList.cs.
namespace StudioEli;

/// <summary>
/// PackageCard sells one package (T16, W07): code, display title, a meta line, a rule, the price with its unit, the
/// terms as key-value rows, the inclusions as + lines and one book button. The featured card takes an accent frame, a
/// badge plate and the primary button; the others are line-framed with a ghost button.
/// </summary>
public class PackageCard : ThemedView
{
    public static readonly BindableProperty CodeProperty = Prop<PackageCard, string?>(nameof(Code), null);
    public static readonly BindableProperty TitleProperty = Prop<PackageCard, string?>(nameof(Title), null);
    public static readonly BindableProperty MetaProperty = Prop<PackageCard, string?>(nameof(Meta), null);
    public static readonly BindableProperty PriceProperty = Prop<PackageCard, string?>(nameof(Price), null);
    public static readonly BindableProperty UnitProperty = Prop<PackageCard, string?>(nameof(Unit), null);
    public static readonly BindableProperty TermsProperty = Prop<PackageCard, IList<KeyValue>?>(nameof(Terms), null, structure: true);
    public static readonly BindableProperty InclusionsProperty = Prop<PackageCard, IList<string>?>(nameof(Inclusions), null, structure: true);
    public static readonly BindableProperty ActionTextProperty = Prop<PackageCard, string?>(nameof(ActionText), null);
    public static readonly BindableProperty BadgeProperty = Prop<PackageCard, string?>(nameof(Badge), null);
    public static readonly BindableProperty IsFeaturedProperty = Prop<PackageCard, bool>(nameof(IsFeatured), false);

    public string? Code { get => (string?)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Meta { get => (string?)GetValue(MetaProperty); set => SetValue(MetaProperty, value); }
    /// <summary>$ 2,800.</summary>
    public string? Price { get => (string?)GetValue(PriceProperty); set => SetValue(PriceProperty, value); }
    /// <summary>/ DAY.</summary>
    public string? Unit { get => (string?)GetValue(UnitProperty); set => SetValue(UnitProperty, value); }
    public IList<KeyValue>? Terms { get => (IList<KeyValue>?)GetValue(TermsProperty); set => SetValue(TermsProperty, value); }
    public IList<string>? Inclusions { get => (IList<string>?)GetValue(InclusionsProperty); set => SetValue(InclusionsProperty, value); }
    public string? ActionText { get => (string?)GetValue(ActionTextProperty); set => SetValue(ActionTextProperty, value); }
    public string? Badge { get => (string?)GetValue(BadgeProperty); set => SetValue(BadgeProperty, value); }
    public bool IsFeatured { get => (bool)GetValue(IsFeaturedProperty); set => SetValue(IsFeaturedProperty, value); }

    public event EventHandler? ActionClicked;

    readonly Panel _frame = new() { Padding = Tokens.Space.S16 };
    readonly TextBlock _code = new(Tokens.Text.Meta, Tokens.Key.AccentText);
    readonly Panel _badge = new() { StrokeThickness = 0, FillInk = Tokens.Key.Accent, Padding = new Thickness(Tokens.Space.S6, Tokens.Space.S2), HorizontalOptions = LayoutOptions.End };
    readonly TextBlock _badgeText = new(Tokens.Text.ExLabel, Tokens.Key.OnAccent);
    readonly TextBlock _title = new(Tokens.Text.DisplayL);
    readonly TextBlock _meta = new(Tokens.Text.Meta, Tokens.Key.InkMuted);
    readonly TextBlock _price = new(Tokens.Text.DisplayM.At(22) with { Family = FontRole.Mono, Weight = 700 });
    readonly TextBlock _unit = new(Tokens.Text.Meta, Tokens.Key.InkMuted) { HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Center };
    readonly KeyValueList _terms = new();
    readonly VerticalStackLayout _inclusions = new() { Spacing = Tokens.Space.S4 };
    readonly Button _action = new();

    public PackageCard()
    {
        _title.Wrapping();
        _badge.Content = _badgeText;
        _action.Clicked += (_, _) => ActionClicked?.Invoke(this, EventArgs.Empty);
        _action.HorizontalOptions = LayoutOptions.Fill;
        var head = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)] };
        head.Add(_code, 0);
        head.Add(_badge, 1);
        var price = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], Padding = new Thickness(0, Tokens.Space.S8, 0, 0) };
        price.Add(_price, 0);
        price.Add(_unit, 1);
        SemanticProperties.SetHeadingLevel(_title, SemanticHeadingLevel.Level3);
        _frame.Content = new VerticalStackLayout
        {
            Spacing = Tokens.Space.S8,
            Children = { head, _title, _meta, Box.HRule(Tokens.Key.Line), price, _terms, _inclusions, _action },
        };
        Content = _frame;
        Ready();
    }

    protected override void Rebuild()
    {
        _terms.Items = Terms;
        _terms.IsVisible = Terms is { Count: > 0 };
        _inclusions.Clear();
        foreach (var line in Inclusions ?? []) _inclusions.Add(new TextBlock(Tokens.Text.Meta.Tracked(.08), null, "+ " + line).Wrapping());
    }

    protected override void Restyle()
    {
        var p = Palette;
        _frame.StrokeInk = IsFeatured ? Tokens.Key.Accent : Tokens.Key.Line;
        _code.Text = Code;
        _badgeText.Text = Badge;
        _badge.IsVisible = !string.IsNullOrEmpty(Badge);
        _title.Text = Title;
        _title.Type = p.IsExtremo ? Tokens.Text.ExTitle : Tokens.Text.DisplayL;
        _meta.Text = Meta;
        _meta.IsVisible = !string.IsNullOrEmpty(Meta);
        _price.Text = Price;
        _unit.Text = Unit;
        _action.Text = ActionText ?? "";
        _action.IsVisible = !string.IsNullOrEmpty(ActionText);
        _action.Kind = IsFeatured ? ButtonKind.Primary : ButtonKind.Ghost;
        SemanticProperties.SetDescription(_price, $"{Price} {Unit}");
    }
}
