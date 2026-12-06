// Depends on: Controls/Motifs/Artwork.cs.
namespace StudioEli;

/// <summary>
/// CollectionCard opens a collection (T15, W01): a 4:3 cover (the image, or the tinted artwork stack with a ghost
/// numeral when there is none), the code and count line, and the title in display type. Hover turns the frame accent in
/// STUDIO ELI families; Extremo lifts the card on surface.
/// </summary>
public class CollectionCard : Pressable
{
    public static readonly BindableProperty SourceProperty = Prop<CollectionCard, ImageSource?>(nameof(Source), null);
    public static readonly BindableProperty CodeProperty = Prop<CollectionCard, string?>(nameof(Code), null);
    public static readonly BindableProperty TitleProperty = Prop<CollectionCard, string?>(nameof(Title), null);
    public static readonly BindableProperty MetaProperty = Prop<CollectionCard, string?>(nameof(Meta), null);
    public static readonly BindableProperty NumeralProperty = Prop<CollectionCard, string?>(nameof(Numeral), null);

    public ImageSource? Source { get => (ImageSource?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    /// <summary>C-03. It also picks the tint pair.</summary>
    public string? Code { get => (string?)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>48 FRAMES · 2025.</summary>
    public string? Meta { get => (string?)GetValue(MetaProperty); set => SetValue(MetaProperty, value); }
    public string? Numeral { get => (string?)GetValue(NumeralProperty); set => SetValue(NumeralProperty, value); }

    readonly Panel _frame = new();
    readonly ArtworkStack _art = new() { AspectRatio = 4d / 3, HasWedge = false };
    readonly TextBlock _code = new(Tokens.Text.Meta, Tokens.Key.AccentText);
    readonly TextBlock _meta = new(Tokens.Text.Meta, Tokens.Key.InkMuted) { HorizontalOptions = LayoutOptions.End };
    readonly TextBlock _title = new(Tokens.Text.DisplayM);

    public CollectionCard()
    {
        _title.Wrapping();
        var line = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)] };
        line.Add(_code, 0);
        line.Add(_meta, 1);
        _frame.Content = new VerticalStackLayout
        {
            Children = { _art, new VerticalStackLayout { Spacing = Tokens.Space.S6, Padding = Tokens.Space.S12, Children = { line, _title } } },
        };
        Content = _frame;
        Ready();
    }

    protected override void OnInteraction(bool pressChanged, bool hoverChanged) => Feedback(_frame);

    protected override void Restyle()
    {
        var p = Palette;
        _art.Source = Source;
        _art.TintId = Code ?? Title;
        _art.HasTint = Source is null;
        _art.HasDither = Source is null;
        _art.Numeral = Source is null ? Numeral : null;
        _code.Text = Code;
        _meta.Text = Meta;
        _title.Text = Title;
        _title.Type = p.IsExtremo ? Tokens.Text.ExCardTitle.At(20) : Tokens.Text.DisplayM;
        var hot = IsHovered && IsEnabled;
        _frame.StrokeInk = hot && !p.IsExtremo ? Tokens.Key.Accent : Tokens.Key.Line;
        _frame.FillInk = hot && p.IsExtremo ? Tokens.Key.Surface : null;
        SemanticProperties.SetDescription(this, string.Join(", ", new[] { Title, Meta }.Where(s => !string.IsNullOrEmpty(s))));
    }
}
