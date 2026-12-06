// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// Fieldset groups fields under a legend in the eyebrow style with a 1 px rule (shared/07). Disabling it disables
/// every field inside; disabled fields are not submitted. The legend is the group's accessible name.
/// </summary>
[ContentProperty(nameof(Child))]
public class Fieldset : ThemedView
{
    public static readonly BindableProperty LegendProperty = Prop<Fieldset, string>(nameof(Legend), "");
    public static readonly BindableProperty ChildProperty = Prop<Fieldset, View?>(nameof(Child), null,
        changed: (f, _, n) => f._slot.Content = n);
    public static readonly BindableProperty DensityProperty = Prop<Fieldset, Density>(nameof(Density), Density.Comfortable);

    public string Legend { get => (string)GetValue(LegendProperty); set => SetValue(LegendProperty, value); }
    /// <summary>The fields, usually a vertical stack.</summary>
    public View? Child { get => (View?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }

    readonly TextBlock _legend = new(Tokens.Text.Eyebrow, Tokens.Key.InkMuted);
    readonly Box _rule = new(Tokens.Key.Rule) { HeightRequest = Tokens.Stroke.Hairline };
    readonly ContentView _slot = new();
    readonly VerticalStackLayout _stack;

    public Fieldset()
    {
        _stack = new VerticalStackLayout { Children = { _legend, _rule, _slot } };
        Content = _stack;
        Ready();
    }

    protected override void Restyle()
    {
        var p = Palette;
        _legend.Text = Legend;
        _legend.Type = p.IsExtremo ? Tokens.Text.ExLabel : Tokens.Text.Eyebrow;
        _legend.Ink = IsEnabled ? Tokens.Key.InkMuted : Tokens.Key.InkFaint;
        _legend.IsVisible = !string.IsNullOrEmpty(Legend);
        _stack.Spacing = Density == Density.Compact ? Tokens.Space.S8 : Tokens.Space.S12;
        _slot.Margin = new Thickness(0, Density == Density.Compact ? Tokens.Space.S4 : Tokens.Space.S8, 0, 0);
        SemanticProperties.SetDescription(_legend, Legend);
        SemanticProperties.SetHeadingLevel(_legend, SemanticHeadingLevel.Level3);
    }
}
