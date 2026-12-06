namespace StudioEli;

public enum FontRole
{
    /// <summary>IBM Plex Mono: labels, body, data, buttons, the wordmark.</summary>
    Mono,
    /// <summary>IBM Plex Sans Condensed: display titles only.</summary>
    Display,
}

/// <summary>One type style from the token file. Tracking is in em.</summary>
public readonly record struct TextStyle(FontRole Family, double Size, double LineHeight, int Weight, double Tracking)
{
    /// <summary>Display type and tracked Mono labels are set UPPERCASE; untracked Mono is sentence case.</summary>
    public bool Uppercase => Family == FontRole.Display || Tracking > 0;

    public TextStyle At(double size) => this with { Size = size };
    public TextStyle Tracked(double em) => this with { Tracking = em };

    /// <summary>The registered font alias. Only real cuts are mapped: weight is never synthesised.</summary>
    public string FontAlias => Family == FontRole.Display
        ? Weight >= 700 ? Fonts.DisplayBold : Fonts.DisplaySemiBold
        : Weight >= 700 ? Fonts.MonoBold : Weight >= 600 ? Fonts.MonoSemiBold : Fonts.MonoRegular;
}

public static class Fonts
{
    public const string MonoRegular = "PlexMono-Regular";
    public const string MonoSemiBold = "PlexMono-SemiBold";
    public const string MonoBold = "PlexMono-Bold";
    public const string DisplaySemiBold = "PlexSansCondensed-SemiBold";
    public const string DisplayBold = "PlexSansCondensed-Bold";

    internal static void Register(IFontCollection fonts)
    {
        fonts.AddFont("IBMPlexMono-Regular.ttf", MonoRegular);
        fonts.AddFont("IBMPlexMono-SemiBold.ttf", MonoSemiBold);
        fonts.AddFont("IBMPlexMono-Bold.ttf", MonoBold);
        fonts.AddFont("IBMPlexSansCondensed-SemiBold.ttf", DisplaySemiBold);
        fonts.AddFont("IBMPlexSansCondensed-Bold.ttf", DisplayBold);
    }
}

public static class TextStyleExtensions
{
    public static T Apply<T>(this T label, TextStyle style) where T : Label
    {
        label.FontFamily = style.FontAlias;
        label.FontSize = style.Size;
        label.FontAutoScalingEnabled = true;
        label.CharacterSpacing = style.Tracking * style.Size;
        // Tight display leading clips single lines on Apple platforms; multipliers under 1 only apply when wrapping.
        label.LineHeight = style.LineHeight >= 1 ? style.LineHeight : -1;
        label.TextTransform = style.Uppercase ? TextTransform.Uppercase : TextTransform.None;
        return label;
    }
}
