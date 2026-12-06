// Depends on: Controls/Inputs/VisibilityGate.cs
namespace StudioEli;

/// <summary>The type roles (K01). Each maps to a style of the STUDIO ELI ramp or, in Extremo themes, the ex- ramp.</summary>
public enum TextRole
{
    /// <summary>Condensed 700, UPPERCASE: page titles. Heading level 1.</summary>
    Display,
    /// <summary>Condensed, UPPERCASE: section and card titles. Heading level 2.</summary>
    Title,
    /// <summary>Mono 600, tracked: section index and label above a title.</summary>
    Eyebrow,
    /// <summary>Mono, tracked, muted: field and column labels.</summary>
    Label,
    /// <summary>Mono 13, sentence case, wraps.</summary>
    Body,
    /// <summary>Mono 10, tracked, muted: counts, dates, secondary data.</summary>
    Meta,
    /// <summary>Mono 13, sentence case: data values.</summary>
    Value,
    /// <summary>An entity code such as S-001: faint, and hidden from assistive tech.</summary>
    Code,
}

/// <summary>
/// Text sets one string in a type role (K01). An Index puts a section number before it; IsLive adds the
/// pulsing square that marks a live eyebrow. Named Value because a member cannot share the class name.
/// </summary>
public class Text : ThemedView
{
    public static readonly BindableProperty ValueProperty = Prop<Text, string?>(nameof(Value), null);
    public static readonly BindableProperty RoleProperty = Prop<Text, TextRole>(nameof(Role), TextRole.Body);
    public static readonly BindableProperty IndexProperty = Prop<Text, string?>(nameof(Index), null);
    public static readonly BindableProperty IsLiveProperty = Prop<Text, bool>(nameof(IsLive), false);
    public static readonly BindableProperty InkProperty = Prop<Text, string?>(nameof(Ink), null);
    public static readonly BindableProperty SizeProperty = Prop<Text, double>(nameof(Size), 0d);
    public static readonly BindableProperty MaxLinesProperty = Prop<Text, int>(nameof(MaxLines), 0);

    /// <summary>The string shown.</summary>
    public string? Value { get => (string?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public TextRole Role { get => (TextRole)GetValue(RoleProperty); set => SetValue(RoleProperty, value); }
    /// <summary>A section index before the text, such as 01, in accent-text.</summary>
    public string? Index { get => (string?)GetValue(IndexProperty); set => SetValue(IndexProperty, value); }
    /// <summary>Adds a pulsing 8 px accent square before the text. Static under reduced motion.</summary>
    public bool IsLive { get => (bool)GetValue(IsLiveProperty); set => SetValue(IsLiveProperty, value); }
    /// <summary>A colour token that replaces the role's own, or null.</summary>
    public string? Ink { get => (string?)GetValue(InkProperty); set => SetValue(InkProperty, value); }
    /// <summary>A size that replaces the role's own, or 0. Display steps: 26, 32, 52, 62, 96, 140.</summary>
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    /// <summary>Line limit, or 0 for the role default: Body wraps freely, everything else is one line.</summary>
    public int MaxLines { get => (int)GetValue(MaxLinesProperty); set => SetValue(MaxLinesProperty, value); }

    readonly Box _live = new(Tokens.Key.Accent) { WidthRequest = 8, HeightRequest = 8, VerticalOptions = LayoutOptions.Center, IsVisible = false };
    readonly TextBlock _index = new(Tokens.Text.Eyebrow, Tokens.Key.AccentText) { IsVisible = false };
    readonly TextBlock _text = new();
    readonly VisibilityGate _gate;

    public Text()
    {
        // A grid, not a horizontal stack, so a wrapping role gets a finite width.
        var row = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star)] };
        _live.Margin = _index.Margin = new Thickness(0, 0, Tokens.Space.S10, 0);
        row.Add(_live, 0);
        row.Add(_index, 1);
        row.Add(_text, 2);
        Content = row;
        AutomationProperties.SetIsInAccessibleTree(_live, false);
        _gate = new VisibilityGate(this, _ => Refresh());
        Ready();
    }

    public Text(TextRole role, string? value) : this()
    {
        Role = role;
        Value = value;
    }

    /// <summary>The style and colour token of a role in a family.</summary>
    public static (TextStyle Style, string Ink) Resolve(TextRole role, bool extremo) => role switch
    {
        TextRole.Display => (extremo ? Tokens.Text.ExDisplayL : Tokens.Text.DisplayPage, Tokens.Key.Ink),
        TextRole.Title => (extremo ? Tokens.Text.ExTitle : Tokens.Text.DisplayM, Tokens.Key.Ink),
        TextRole.Eyebrow => (extremo ? Tokens.Text.ExLabel : Tokens.Text.Eyebrow, extremo ? Tokens.Key.InkMuted : Tokens.Key.AccentText),
        TextRole.Label => (extremo ? Tokens.Text.ExLabel : Tokens.Text.Label, extremo ? Tokens.Key.InkFaint : Tokens.Key.InkMuted),
        TextRole.Body => (extremo ? Tokens.Text.ExBody : Tokens.Text.Body, Tokens.Key.Ink),
        TextRole.Meta => (extremo ? Tokens.Text.ExMeta : Tokens.Text.Meta, Tokens.Key.InkMuted),
        TextRole.Value => (extremo ? Tokens.Text.ExBody.At(13) with { LineHeight = 1.4 } : Tokens.Text.Value, Tokens.Key.Ink),
        _ => (extremo ? Tokens.Text.ExMeta : Tokens.Text.Meta, Tokens.Key.InkFaint),
    };

    protected override void Restyle()
    {
        var p = Palette;
        var (style, ink) = Resolve(Role, p.IsExtremo);
        if (Size > 0) style = style.At(Size);
        _text.Type = style;
        _text.Ink = Ink ?? ink;
        _text.Text = Value;
        var lines = MaxLines > 0 ? MaxLines : Role == TextRole.Body ? -1 : 1;
        _text.MaxLines = lines;
        _text.LineBreakMode = lines == 1 ? LineBreakMode.TailTruncation : LineBreakMode.WordWrap;
        // Leading only when wrapping: on a single line Apple platforms push the glyphs below centre.
        _text.LineHeight = lines != 1 && style.LineHeight >= 1 ? style.LineHeight : -1;

        _index.IsVisible = !string.IsNullOrEmpty(Index);
        _index.Text = Index;
        _index.Type = style.Family == FontRole.Mono ? style : Tokens.Text.Eyebrow;

        SemanticProperties.SetHeadingLevel(this, Role switch
        {
            TextRole.Display => SemanticHeadingLevel.Level1,
            TextRole.Title => SemanticHeadingLevel.Level2,
            _ => SemanticHeadingLevel.None,
        });
        AutomationProperties.SetIsInAccessibleTree(this, Role != TextRole.Code);
        SemanticProperties.SetDescription(this, string.IsNullOrEmpty(Index) ? Value : $"{Index} {Value}");

        _live.IsVisible = IsLive;
        var pulse = IsLive && _gate.IsOpen && !Motion.Reduced;
        if (pulse && !this.AnimationIsRunning("se-live"))
            new Animation(v => _live.Opacity = 1 - .7 * Math.Sin(Math.PI * v), 0, 1).Commit(this, "se-live", 16, 1600, Easing.Linear, repeat: () => IsLive && _gate.IsOpen);
        else if (!pulse)
        {
            this.AbortAnimation("se-live");
            _live.Opacity = 1;
        }
    }
}
