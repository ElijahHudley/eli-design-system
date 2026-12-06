// Depends on: Controls/Motifs.cs (SectionMarker)
namespace StudioEli;

/// <summary>
/// FormSection is a titled block inside a long form (shared/07). STUDIO ELI families set "01 · TITLE" in the section
/// style over a rule; Extremo uses the SectionMarker. Sections sit space-32 apart.
/// </summary>
[ContentProperty(nameof(Child))]
public class FormSection : ThemedView
{
    public static readonly BindableProperty TitleProperty = Prop<FormSection, string>(nameof(Title), "");
    public static readonly BindableProperty IndexProperty = Prop<FormSection, string?>(nameof(Index), null);
    public static readonly BindableProperty ChildProperty = Prop<FormSection, View?>(nameof(Child), null,
        changed: (s, _, n) => s._slot.Content = n);

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>The section number: 01.</summary>
    public string? Index { get => (string?)GetValue(IndexProperty); set => SetValue(IndexProperty, value); }
    public View? Child { get => (View?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }

    readonly TextBlock _index = new(Tokens.Text.Section, Tokens.Key.AccentText);
    readonly TextBlock _title = new(Tokens.Text.Section, Tokens.Key.Ink);
    readonly HorizontalStackLayout _plain;
    readonly VerticalStackLayout _plainHeader;
    readonly SectionMarker _marker = new();
    readonly ContentView _slot = new();

    public FormSection()
    {
        _plain = new HorizontalStackLayout { Spacing = Tokens.Space.S14, Children = { _index, _title } };
        _plainHeader = new VerticalStackLayout { Spacing = Tokens.Space.S12, Children = { _plain, Box.HRule() } };
        SemanticProperties.SetHeadingLevel(_title, SemanticHeadingLevel.Level2);
        AutomationProperties.SetIsInAccessibleTree(_index, false);
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S20, Children = { _plainHeader, _marker, _slot } };
        Ready();
    }

    protected override void Restyle()
    {
        var ex = Palette.IsExtremo;
        _plainHeader.IsVisible = !ex;
        _marker.IsVisible = ex;
        _marker.Index = Index;
        _marker.Label = Title;
        _index.Text = Index;
        _index.IsVisible = !string.IsNullOrEmpty(Index);
        _title.Text = Title;
    }
}
