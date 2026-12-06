// Depends on: Controls/Kit.cs (RatioBox).
namespace StudioEli;

public enum JournalLayout
{
    /// <summary>A thumbnail beside the meta line and title, with an arrow at the end: the journal list.</summary>
    Row,
    /// <summary>A large image over the meta line and a display title: the latest entry.</summary>
    Feature,
}

/// <summary>
/// JournalCard links to one journal entry (T18, W06): the image (thumbnail or feature), an accent-text meta line
/// (/ 08 · JOURNAL · 2025.10.02 · 6 MIN), the title in display type and, in rows, an arrow. A badge plate (LATEST) sits
/// on the feature image. Rows hover to surface; the whole card is one link.
/// </summary>
public class JournalCard : Pressable
{
    public static readonly BindableProperty FormatProperty = Prop<JournalCard, JournalLayout>(nameof(Format), JournalLayout.Row, structure: true);
    public static readonly BindableProperty SourceProperty = Prop<JournalCard, ImageSource?>(nameof(Source), null);
    public static readonly BindableProperty MetaProperty = Prop<JournalCard, string?>(nameof(Meta), null);
    public static readonly BindableProperty TitleProperty = Prop<JournalCard, string?>(nameof(Title), null);
    public static readonly BindableProperty BadgeProperty = Prop<JournalCard, string?>(nameof(Badge), null);

    public JournalLayout Format { get => (JournalLayout)GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public ImageSource? Source { get => (ImageSource?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    public string? Meta { get => (string?)GetValue(MetaProperty); set => SetValue(MetaProperty, value); }
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Badge { get => (string?)GetValue(BadgeProperty); set => SetValue(BadgeProperty, value); }

    readonly RatioBox _art = new();
    readonly Image _image = new() { Aspect = Aspect.AspectFill };
    readonly Panel _badge = new() { StrokeThickness = 0, FillInk = Tokens.Key.Accent, Padding = new Thickness(Tokens.Space.S6, Tokens.Space.S2), Margin = Tokens.Space.S8, HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start };
    readonly TextBlock _badgeText = new(Tokens.Text.ExLabel, Tokens.Key.OnAccent);
    readonly TextBlock _meta = new(Tokens.Text.Meta, Tokens.Key.AccentText);
    readonly TextBlock _title = new(Tokens.Text.DisplayM.At(20));
    readonly TextBlock _arrow = new(Tokens.Text.Value, Tokens.Key.Ink, "→") { VerticalOptions = LayoutOptions.Center };
    readonly Grid _root = [];
    readonly Box _fill = new(Tokens.Key.Surface);

    public JournalCard()
    {
        _title.Wrapping();
        _badge.Content = _badgeText;
        foreach (var layer in new View[] { new Box(Tokens.Key.Stage), _image, _badge }) _art.Children.Add(layer);
        _art.IsClippedToBounds = true;
        AutomationProperties.SetIsInAccessibleTree(_art, false);
        AutomationProperties.SetExcludedWithChildren(_art, true);
        DisplayParts.Decorative(_arrow);
        Content = _root;
        Ready();
    }

    protected override void Rebuild()
    {
        _root.Clear();
        _root.RowDefinitions.Clear();
        _root.ColumnDefinitions.Clear();
        var text = new VerticalStackLayout { Spacing = Tokens.Space.S4, VerticalOptions = LayoutOptions.Center, Children = { _meta, _title } };
        _root.Add(_fill);
        if (Format == JournalLayout.Row)
        {
            _root.ColumnDefinitions = [new(new GridLength(64)), new(GridLength.Star), new(GridLength.Auto)];
            _root.ColumnSpacing = Tokens.Space.S12;
            _root.Padding = new Thickness(0, Tokens.Space.S12);
            Grid.SetColumnSpan(_fill, 3);
            _art.Ratio = 1;
            _root.Add(_art, 0);
            _root.Add(text, 1);
            _root.Add(_arrow, 2);
            var rule = Box.HRule();
            _root.Add(rule, 0);
            Grid.SetColumnSpan(rule, 3);
            rule.Margin = new Thickness(0, 0, 0, -Tokens.Space.S12);
        }
        else
        {
            _root.RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)];
            _root.RowSpacing = Tokens.Space.S12;
            _root.Padding = 0;
            Grid.SetRowSpan(_fill, 2);
            _art.Ratio = 4d / 3;
            _root.Add(_art, 0, 0);
            _root.Add(text, 0, 1);
        }
    }

    protected override void OnInteraction(bool pressChanged, bool hoverChanged) => Feedback(_root);

    protected override void Restyle()
    {
        var p = Palette;
        var row = Format == JournalLayout.Row;
        _image.Source = Source;
        _meta.Text = Meta;
        _meta.IsVisible = !string.IsNullOrEmpty(Meta);
        _title.Text = Title;
        _title.Type = row ? (p.IsExtremo ? Tokens.Text.ExCardTitle.At(18) : Tokens.Text.DisplayM.At(20)) : (p.IsExtremo ? Tokens.Text.ExTitle : Tokens.Text.DisplayL);
        _title.Ink = IsHovered && !row ? Tokens.Key.AccentText : Tokens.Key.Ink;
        _badgeText.Text = Badge;
        _badge.IsVisible = !string.IsNullOrEmpty(Badge);
        _fill.IsVisible = row && IsHovered;
        SemanticProperties.SetDescription(this, string.Join(", ", new[] { Title, Meta }.Where(s => !string.IsNullOrEmpty(s))));
    }
}
