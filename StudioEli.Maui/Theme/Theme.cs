namespace StudioEli;

/// <summary>Applies a theme to the app or to one subtree, and holds the rules that derive colours.</summary>
public static class Theme
{
    /// <summary>The palette applied to the whole app.</summary>
    public static Palette Current { get; private set; } = Palette.Default;

    public static event EventHandler? Changed;

    /// <summary>Themes the whole app. Call once at start, and again when the person changes theme or accent.</summary>
    public static void Apply(ThemeId theme, Color? accent = null, Color? hot = null)
    {
        Current = new Palette(theme, accent, hot);
        if (Application.Current is { } app) Write(app.Resources, Current);
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>
    /// Writes a palette into a resource dictionary: the palette itself for the controls,
    /// and every colour under its token name for <c>{DynamicResource ink}</c>.
    /// </summary>
    public static void Write(ResourceDictionary resources, Palette palette)
    {
        foreach (var key in palette.Keys) resources[key] = palette[key];
        resources[Palette.ResourceKey] = palette;
    }

    /// <summary>The theme of the same family for the system's light or dark setting.</summary>
    public static ThemeId ForAppTheme(ThemeId family, AppTheme appTheme)
    {
        var dark = appTheme == AppTheme.Dark;
        return family switch
        {
            ThemeId.Paper or ThemeId.Midnight => dark ? ThemeId.Midnight : ThemeId.Paper,
            ThemeId.NeutralLight or ThemeId.NeutralDark => dark ? ThemeId.NeutralDark : ThemeId.NeutralLight,
            _ => dark ? ThemeId.ExtremoDark : ThemeId.ExtremoLight,
        };
    }

    /// <summary>
    /// The onLight rule: the text value of a fill colour on a light ground.
    /// L = 0.2126R + 0.7152G + 0.0722B on gamma-encoded sRGB; above 0.42 each channel is
    /// multiplied by max(0.32, (0.42 / L) * 0.62).
    /// </summary>
    public static Color OnLight(Color c)
    {
        var l = 0.2126f * c.Red + 0.7152f * c.Green + 0.0722f * c.Blue;
        if (l <= 0.42f) return c;
        var k = MathF.Max(0.32f, 0.42f / l * 0.62f);
        return new Color(c.Red * k, c.Green * k, c.Blue * k, c.Alpha);
    }

    static readonly (string A, string B)[] TintPairs =
    [
        ("#0A1826", "#254B6E"), ("#1A0D20", "#4A2A5A"), ("#04101C", "#0E3A5C"), ("#241A08", "#5A4318"),
        ("#0D2016", "#1F5A3A"), ("#221010", "#5A2828"), ("#001A2E", "#004466"),
    ];

    /// <summary>The Extremo artwork tint pair for an entity id: the id is hashed into the seven pairs.</summary>
    public static (Color A, Color B) ArtworkTint(string? id)
    {
        uint h = 2166136261;
        foreach (var ch in id ?? "") h = (h ^ ch) * 16777619;
        var (a, b) = TintPairs[(int)(h % (uint)TintPairs.Length)];
        return (Palette.Parse(a), Palette.Parse(b));
    }

    /// <summary>The 135 degree artwork tint: A at .85, B at .65.</summary>
    internal static Brush ArtworkBrush(string? id)
    {
        var (a, b) = ArtworkTint(id);
        return new LinearGradientBrush(
            [new GradientStop(a.WithAlpha(.85f), 0), new GradientStop(b.WithAlpha(.65f), 1)],
            new Point(0, 0), new Point(1, 1));
    }
}
