// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// Card frames one piece of content (K26): a 1 px line border, no fill, an optional code and title, then the child.
/// Interactive cards answer hover: the border turns accent in STUDIO ELI; Extremo cards take the surface fill and lift
/// to 1.03. Selected cards keep the accent border. No shadow.
/// </summary>
public class Card : Pressable
{
    public static readonly BindableProperty CodeProperty = Prop<Card, string?>(nameof(Code), null);
    public static readonly BindableProperty TitleProperty = Prop<Card, string?>(nameof(Title), null);
    public static readonly BindableProperty MetaProperty = Prop<Card, string?>(nameof(Meta), null);
    public static readonly BindableProperty ChildProperty = Prop<Card, View?>(nameof(Child), null, structure: true);
    public static readonly BindableProperty IsInteractiveProperty = Prop<Card, bool>(nameof(IsInteractive), false);
    public static readonly BindableProperty IsSelectedProperty = Prop<Card, bool>(nameof(IsSelected), false);
    public static readonly BindableProperty BadgeProperty = Prop<Card, string?>(nameof(Badge), null);

    /// <summary>The index above the title: P-02.</summary>
    public string? Code { get => (string?)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Meta { get => (string?)GetValue(MetaProperty); set => SetValue(MetaProperty, value); }
    public View? Child { get => (View?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }
    /// <summary>The whole card is one control: hover and press feedback, Clicked.</summary>
    public bool IsInteractive { get => (bool)GetValue(IsInteractiveProperty); set => SetValue(IsInteractiveProperty, value); }
    public bool IsSelected { get => (bool)GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }
    /// <summary>A plate in the top corner: POPULAR, LATEST.</summary>
    public string? Badge { get => (string?)GetValue(BadgeProperty); set => SetValue(BadgeProperty, value); }

    readonly Panel _frame = new() { Padding = Tokens.Space.S16 };
    readonly TextBlock _code = new(Tokens.Text.Meta, Tokens.Key.AccentText);
    readonly TextBlock _title = new(Tokens.Text.DisplayL);
    readonly TextBlock _meta = new(Tokens.Text.Meta, Tokens.Key.InkMuted);
    readonly Panel _badge = new() { StrokeThickness = 0, FillInk = Tokens.Key.Accent, Padding = new Thickness(Tokens.Space.S6, Tokens.Space.S2), HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Start };
    readonly TextBlock _badgeText = new(Tokens.Text.ExLabel, Tokens.Key.OnAccent);
    readonly ContentView _child = new();

    public Card()
    {
        _title.Wrapping();
        _badge.Content = _badgeText;
        var head = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)] };
        head.Add(_code, 0);
        head.Add(_badge, 1);
        _frame.Content = new VerticalStackLayout { Spacing = Tokens.Space.S8, Children = { head, _title, _meta, _child } };
        Content = _frame;
        Ready();
    }

    protected override void Rebuild() => _child.Content = Child;

    protected override void OnInteraction(bool pressChanged, bool hoverChanged)
    {
        if (!IsInteractive) return;
        if (pressChanged || hoverChanged) Feedback(_frame);
    }

    protected override void Restyle()
    {
        var p = Palette;
        _code.Text = Code;
        _code.IsVisible = !string.IsNullOrEmpty(Code);
        _badgeText.Text = Badge;
        _badge.IsVisible = !string.IsNullOrEmpty(Badge);
        _title.Text = Title;
        _title.IsVisible = !string.IsNullOrEmpty(Title);
        _title.Type = p.IsExtremo ? Tokens.Text.ExCardTitle.At(22) : Tokens.Text.DisplayL;
        _meta.Text = Meta;
        _meta.IsVisible = !string.IsNullOrEmpty(Meta);
        var hot = IsInteractive && IsEnabled && IsHovered;
        _frame.StrokeInk = IsSelected || (hot && !p.IsExtremo) ? Tokens.Key.Accent : Tokens.Key.Line;
        _frame.FillInk = hot && p.IsExtremo ? Tokens.Key.Surface : null;
        if (IsInteractive) SemanticProperties.SetDescription(this, string.Join(", ", new[] { Code, Title, Meta }.Where(s => !string.IsNullOrEmpty(s))));
    }
}
