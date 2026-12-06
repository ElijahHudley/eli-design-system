// Depends on: nothing beyond the foundation (adds one internal method to the partial Palette).
namespace StudioEli;

public enum Ground
{
    Bg,
    Surface,
    Elevated,
    Stage,
    /// <summary>inverse-bg, with every text, rule and accent-text role mapped to its on-inverse value.</summary>
    Inverse,
}

/// <summary>
/// Surface sets a ground under its content and the text roles that read on it (layout, NEW). Bg, Surface,
/// Elevated and Stage only change the fill; Inverse re-themes the subtree so ink, rules and accent text
/// read on inverse-bg without the content knowing.
/// </summary>
public class Surface : ThemedView
{
    public static readonly BindableProperty GroundProperty = Prop<Surface, Ground>(nameof(Ground), Ground.Surface);
    public static readonly BindableProperty ChildProperty = Prop<Surface, View?>(nameof(Child), null,
        changed: (s, _, n) => s._scope.Content = n);

    public Ground Ground { get => (Ground)GetValue(GroundProperty); set => SetValue(GroundProperty, value); }
    public View? Child { get => (View?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }

    readonly ContentView _scope = new();

    public Surface()
    {
        Content = _scope;
        Ready();
    }

    public Surface(Ground ground, View? child = null) : this()
    {
        Ground = ground;
        Child = child;
    }

    protected override void Restyle()
    {
        var p = Palette;
        var palette = Ground == Ground.Inverse ? p.Inverted() : p;
        Theme.Write(_scope.Resources, palette);
        BackgroundColor = palette[Ground switch
        {
            Ground.Bg => Tokens.Key.Bg,
            Ground.Elevated => Tokens.Key.Elevated,
            Ground.Stage => Tokens.Key.Stage,
            Ground.Inverse => Tokens.Key.Bg,
            _ => Tokens.Key.Surface,
        }];
    }
}

public sealed partial class Palette
{
    Palette(Palette source, IReadOnlyDictionary<string, string> remap)
    {
        Theme = source.Theme;
        foreach (var key in source.Keys) _colors[key] = remap.TryGetValue(key, out var to) ? source[to] : source[key];
    }

    /// <summary>The same theme read on inverse-bg: grounds become inverse-bg, ink becomes bg (inverse-ink),
    /// muted and faint text inverse-muted, rules inverse-rule, accent-text accent-on-inverse.</summary>
    internal Palette Inverted() => new(this, InverseMap);

    static readonly Dictionary<string, string> InverseMap = new()
    {
        [Tokens.Key.Bg] = Tokens.Key.InverseBg,
        [Tokens.Key.Surface] = Tokens.Key.InverseBg,
        [Tokens.Key.Elevated] = Tokens.Key.InverseBg,
        [Tokens.Key.Stage] = Tokens.Key.InverseBg,
        [Tokens.Key.Chrome] = Tokens.Key.InverseBg,
        [Tokens.Key.Ink] = Tokens.Key.Bg,
        [Tokens.Key.InkDim] = Tokens.Key.Bg,
        [Tokens.Key.InkMuted] = Tokens.Key.InverseMuted,
        [Tokens.Key.InkFaint] = Tokens.Key.InverseMuted,
        [Tokens.Key.Line] = Tokens.Key.InverseRule,
        [Tokens.Key.Rule] = Tokens.Key.InverseRule,
        [Tokens.Key.RuleFaint] = Tokens.Key.InverseRule,
        [Tokens.Key.Grid] = Tokens.Key.InverseRule,
        [Tokens.Key.Dot] = Tokens.Key.InverseRule,
        [Tokens.Key.AccentText] = Tokens.Key.AccentOnInverse,
        [Tokens.Key.InverseBg] = Tokens.Key.Bg,
        [Tokens.Key.InverseMuted] = Tokens.Key.InkMuted,
        [Tokens.Key.InverseRule] = Tokens.Key.Rule,
    };
}
