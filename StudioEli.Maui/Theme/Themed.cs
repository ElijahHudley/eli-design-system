namespace StudioEli;

/// <summary>A view that restyles itself when the palette above it changes.</summary>
public interface IThemed
{
    void ApplyTheme(Palette palette);
}

/// <summary>Binds a view to the palette of the nearest themed ancestor (a ThemeScope, or the app).</summary>
public static class Themed
{
    public static readonly BindableProperty PaletteProperty = BindableProperty.CreateAttached(
        "Palette", typeof(Palette), typeof(Themed), Palette.Default,
        propertyChanged: (b, _, n) => (b as IThemed)?.ApplyTheme((Palette?)n ?? Palette.Default));

    public static Palette GetPalette(BindableObject view) => (Palette?)view.GetValue(PaletteProperty) ?? Palette.Default;

    public static void Attach(Element view) => view.SetDynamicResource(PaletteProperty, Palette.ResourceKey);
}

/// <summary>Themes its subtree. Use it for a surface that differs from the app theme, such as a release page.</summary>
public class ThemeScope : ContentView
{
    public static readonly BindableProperty ThemeProperty = BindableProperty.Create(
        nameof(Theme), typeof(ThemeId), typeof(ThemeScope), ThemeId.Paper, propertyChanged: (b, _, _) => ((ThemeScope)b).Update());
    public static readonly BindableProperty AccentProperty = BindableProperty.Create(
        nameof(Accent), typeof(Color), typeof(ThemeScope), null, propertyChanged: (b, _, _) => ((ThemeScope)b).Update());
    public static readonly BindableProperty HotProperty = BindableProperty.Create(
        nameof(Hot), typeof(Color), typeof(ThemeScope), null, propertyChanged: (b, _, _) => ((ThemeScope)b).Update());
    public static readonly BindableProperty FillProperty = BindableProperty.Create(
        nameof(Fill), typeof(string), typeof(ThemeScope), Tokens.Key.Bg, propertyChanged: (b, _, _) => ((ThemeScope)b).Update());

    public ThemeId Theme { get => (ThemeId)GetValue(ThemeProperty); set => SetValue(ThemeProperty, value); }
    /// <summary>The chosen accent, or null for the theme's own.</summary>
    public Color? Accent { get => (Color?)GetValue(AccentProperty); set => SetValue(AccentProperty, value); }
    public Color? Hot { get => (Color?)GetValue(HotProperty); set => SetValue(HotProperty, value); }
    /// <summary>Token that fills the scope, or null for none.</summary>
    public string? Fill { get => (string?)GetValue(FillProperty); set => SetValue(FillProperty, value); }

    public Palette Palette { get; private set; } = Palette.Default;

    public ThemeScope() => Update();

    void Update()
    {
        Palette = new Palette(Theme, Accent, Hot);
        StudioEli.Theme.Write(Resources, Palette);
        BackgroundColor = Fill is null ? null : Palette[Fill];
    }
}
