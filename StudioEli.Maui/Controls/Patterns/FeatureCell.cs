// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// FeatureCell is a text-only tile in a ruled grid of features (T28, extremo C-09 web feature cell): an accent-text code,
/// a condensed 30 title and a Mono 13 body. Lay several in a Grid; each draws its own end and bottom rules so the grid
/// reads as ruled.
/// </summary>
public class FeatureCell : ThemedView
{
    public static readonly BindableProperty CodeProperty = Prop<FeatureCell, string?>(nameof(Code), null);
    public static readonly BindableProperty TitleProperty = Prop<FeatureCell, string?>(nameof(Title), null);
    public static readonly BindableProperty BodyProperty = Prop<FeatureCell, string?>(nameof(Body), null);
    public static readonly BindableProperty IconProperty = Prop<FeatureCell, IconKind?>(nameof(Icon), null);

    public string? Code { get => (string?)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Body { get => (string?)GetValue(BodyProperty); set => SetValue(BodyProperty, value); }
    /// <summary>An optional glyph beside the code.</summary>
    public IconKind? Icon { get => (IconKind?)GetValue(IconProperty); set => SetValue(IconProperty, value); }

    readonly TextBlock _code = new(Tokens.Text.Meta, Tokens.Key.AccentText);
    readonly Icon _icon = new(IconKind.Songs, Tokens.Sizes.IconM, Tokens.Key.AccentText);
    readonly TextBlock _title = new(Tokens.Text.DisplayL.At(30));
    readonly TextBlock _body = new(Tokens.Text.Body, Tokens.Key.InkMuted);

    public FeatureCell()
    {
        _title.Wrapping();
        _body.Wrapping();
        var head = new HorizontalStackLayout { Spacing = Tokens.Space.S8, Children = { _icon, _code } };
        var stack = new VerticalStackLayout { Spacing = Tokens.Space.S10, Padding = Tokens.Space.S20, Children = { head, _title, _body } };
        var end = Box.VRule();
        end.HorizontalOptions = LayoutOptions.End;
        Content = new Grid { Children = { stack, end, Box.HRule() } };
        Ready();
    }

    protected override void Restyle()
    {
        var p = Palette;
        _code.Text = Code;
        _icon.IsVisible = Icon is not null;
        if (Icon is { } kind) _icon.Kind = kind;
        _title.Text = Title;
        _title.Type = p.IsExtremo ? Tokens.Text.ExTitle.At(30) : Tokens.Text.DisplayL.At(30);
        _body.Text = Body;
        _body.Type = p.IsExtremo ? Tokens.Text.ExBody.At(13) : Tokens.Text.Body;
        _body.IsVisible = !string.IsNullOrEmpty(Body);
    }
}
