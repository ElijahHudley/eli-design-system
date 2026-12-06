// Depends on: Tokens/Tokens.Inputs.cs
namespace StudioEli;

/// <summary>
/// Container holds page content at a readable width with side padding per breakpoint (layout, NEW):
/// 16 / 24 / 40 in STUDIO ELI families and 18 / 40 / 80 in Extremo, at under 720, 720 and 1024 and wider.
/// Content beyond MaxWidth is centred.
/// </summary>
public class Container : ThemedView
{
    public static readonly BindableProperty MaxWidthProperty = Prop<Container, double>(nameof(MaxWidth), 0d);
    public static readonly BindableProperty ChildProperty = Prop<Container, View?>(nameof(Child), null,
        changed: (c, _, n) => c.Content = n);

    /// <summary>The widest the content gets, or 0 for the family cap: 1680 in Extremo, 1360 elsewhere.</summary>
    public double MaxWidth { get => (double)GetValue(MaxWidthProperty); set => SetValue(MaxWidthProperty, value); }
    public View? Child { get => (View?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }

    public Container()
    {
        SizeChanged += (_, _) => Refresh();
        Ready();
    }

    /// <summary>The side padding for a width in the given family.</summary>
    public static double SidePadding(double width, bool extremo) => width switch
    {
        >= Tokens.Bp.Full => extremo ? Tokens.Gutter.ExtremoWide : Tokens.Gutter.Wide,
        >= Tokens.Bp.Compact => extremo ? Tokens.Gutter.ExtremoMedium : Tokens.Gutter.Medium,
        _ => extremo ? Tokens.Gutter.ExtremoNarrow : Tokens.Gutter.Narrow,
    };

    protected override void Restyle()
    {
        if (Width <= 0) return;
        var p = Palette;
        var cap = MaxWidth > 0 ? MaxWidth : p.IsExtremo ? Tokens.Bp.Cap : Tokens.Gutter.Cap;
        var side = SidePadding(Width, p.IsExtremo);
        var extra = Math.Max(0, (Width - 2 * side - cap) / 2);
        var padding = new Thickness(side + extra, 0);
        if (Padding != padding) Padding = padding;
    }
}
