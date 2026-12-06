// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// AppBar is the phone top bar (P01): a leading slot (back, menu, or the consumer's mark), a title over an optional
/// tracked subtitle, and trailing actions. 46 tall in Extremo, 52 in STUDIO ELI families, with a hairline under it.
/// The title is the page heading for assistive technology.
/// </summary>
public class AppBar : ThemedView
{
    public static readonly BindableProperty TitleProperty = Prop<AppBar, string?>(nameof(Title), null);
    public static readonly BindableProperty SubtitleProperty = Prop<AppBar, string?>(nameof(Subtitle), null);
    public static readonly BindableProperty LeadingProperty = Prop<AppBar, View?>(nameof(Leading), null, structure: true);
    public static readonly BindableProperty ActionsProperty = Prop<AppBar, IList<View>?>(nameof(Actions), null, structure: true);
    public static readonly BindableProperty IsLargeTitleProperty = Prop<AppBar, bool>(nameof(IsLargeTitle), false);
    public static readonly BindableProperty HasRuleProperty = Prop<AppBar, bool>(nameof(HasRule), true);

    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>TEST.ELIPHOTO · 248.</summary>
    public string? Subtitle { get => (string?)GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    /// <summary>Back, menu, or the consumer's mark. The bar has no logo of its own.</summary>
    public View? Leading { get => (View?)GetValue(LeadingProperty); set => SetValue(LeadingProperty, value); }
    /// <summary>Trailing icon buttons, in order.</summary>
    public IList<View>? Actions { get => (IList<View>?)GetValue(ActionsProperty); set => SetValue(ActionsProperty, value); }
    /// <summary>Display-type title for library roots: ALL PHOTOGRAPHS.</summary>
    public bool IsLargeTitle { get => (bool)GetValue(IsLargeTitleProperty); set => SetValue(IsLargeTitleProperty, value); }
    public bool HasRule { get => (bool)GetValue(HasRuleProperty); set => SetValue(HasRuleProperty, value); }

    readonly Grid _bar = new()
    {
        ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
        ColumnSpacing = Tokens.Space.S12,
        Padding = new Thickness(Tokens.Space.S16, 0, Tokens.Space.S8, 0),
    };
    readonly ContentView _leading = new() { VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _title = new(Tokens.Text.ExCardTitle) { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    readonly TextBlock _subtitle = new(Tokens.Text.Meta, Tokens.Key.InkMuted) { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    readonly HorizontalStackLayout _actions = new() { Spacing = Tokens.Space.S4, VerticalOptions = LayoutOptions.Center };
    readonly Box _rule = Box.HRule();
    readonly Box _fill = new(Tokens.Key.Bg);

    public AppBar()
    {
        var text = new VerticalStackLayout { Spacing = Tokens.Space.S2, VerticalOptions = LayoutOptions.Center, Children = { _title, _subtitle } };
        _bar.Add(_leading, 0);
        _bar.Add(text, 1);
        _bar.Add(_actions, 2);
        SemanticProperties.SetHeadingLevel(_title, SemanticHeadingLevel.Level1);
        Content = new Grid { Children = { _fill, _bar, _rule } };
        Ready();
    }

    protected override void Rebuild()
    {
        _leading.Content = Leading;
        _leading.IsVisible = Leading is not null;
        _actions.Clear();
        foreach (var action in Actions ?? []) _actions.Add(action);
    }

    protected override void Restyle()
    {
        var p = Palette;
        var bar = p.IsExtremo ? Tokens.Sizes.Header : Tokens.Measure.HeaderSe;
        _title.Type = IsLargeTitle ? Tokens.Text.DisplayM : p.IsExtremo ? Tokens.Text.ExCardTitle : Tokens.Text.Section;
        HeightRequest = IsLargeTitle && !string.IsNullOrEmpty(Subtitle) ? bar + Tokens.Space.S24 : bar;
        _title.Text = Title;
        _subtitle.Text = Subtitle;
        _subtitle.IsVisible = !string.IsNullOrEmpty(Subtitle);
        _rule.IsVisible = HasRule;
    }
}
