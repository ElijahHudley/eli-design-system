using System.Globalization;

namespace StudioEli;

/// <summary>The resolved colours of one theme. Immutable; Theme.Apply builds a new one on every change.</summary>
public sealed partial class Palette
{
    /// <summary>Resource key the palette is stored under. Themed controls bind to it.</summary>
    public const string ResourceKey = "studio-eli-palette";

    public static readonly Palette Default = new(ThemeId.Paper);

    readonly Dictionary<string, Color> _colors = new();

    public ThemeId Theme { get; }
    public bool IsExtremo => Theme is ThemeId.ExtremoDark or ThemeId.ExtremoLight;
    public bool IsDark => Theme is ThemeId.Midnight or ThemeId.NeutralDark or ThemeId.ExtremoDark;
    public IEnumerable<string> Keys => _colors.Keys;

    public Color this[string key] => _colors.TryGetValue(key, out var c) ? c : Colors.Magenta;

    /// <param name="accent">A chosen accent (accent-signal, accent-ex-volt and so on). The dependent tokens follow it.</param>
    /// <param name="hot">A chosen hot marker colour. Extremo only.</param>
    public Palette(ThemeId theme, Color? accent = null, Color? hot = null)
    {
        Theme = theme;
        var source = Tokens.ColorSource[(int)theme];

        Color Resolve(string key, int depth = 0)
        {
            if (accent is not null)
            {
                switch (key)
                {
                    case Tokens.Key.Accent:
                        return accent;
                    // Alpha washes of the accent keep their alpha and take the chosen hue.
                    case Tokens.Key.AccentDim or Tokens.Key.AccentMid when source[key].StartsWith('#'):
                        return accent.WithAlpha(Parse(source[key]).Alpha);
                    // Accent mixed over bg: 14 percent paper, 18 percent midnight.
                    case Tokens.Key.AccentTint when source[key].StartsWith('#'):
                        return Mix(Resolve(Tokens.Key.Bg), accent, theme == ThemeId.Midnight ? .18f : .14f);
                    // A literal accent-text is the darkened value of the default accent: derive it again.
                    case Tokens.Key.AccentText when source[key].StartsWith('#'):
                        return StudioEli.Theme.OnLight(accent);
                }
            }
            if (hot is not null)
            {
                if (key == Tokens.Key.Hot) return hot;
                if (key == Tokens.Key.HotText && source[key].StartsWith('#')) return StudioEli.Theme.OnLight(hot);
            }
            var v = source[key];
            if (v.StartsWith('{') && depth < 8) return Resolve(v[1..^1], depth + 1);
            return Parse(v);
        }

        foreach (var key in source.Keys) _colors[key] = Resolve(key);
    }

    /// <summary>Parses the CSS forms the token file uses: #RGB, #RRGGBB, #RRGGBBAA.</summary>
    internal static Color Parse(string hex)
    {
        var h = hex.TrimStart('#');
        if (h.Length == 3) h = string.Concat(h.Select(c => $"{c}{c}"));
        var r = int.Parse(h.AsSpan(0, 2), NumberStyles.HexNumber);
        var g = int.Parse(h.AsSpan(2, 2), NumberStyles.HexNumber);
        var b = int.Parse(h.AsSpan(4, 2), NumberStyles.HexNumber);
        var a = h.Length >= 8 ? int.Parse(h.AsSpan(6, 2), NumberStyles.HexNumber) : 255;
        return Color.FromRgba(r, g, b, a);
    }

    internal static Color Mix(Color under, Color over, float amount) => new(
        under.Red + (over.Red - under.Red) * amount,
        under.Green + (over.Green - under.Green) * amount,
        under.Blue + (over.Blue - under.Blue) * amount,
        1f);
}
