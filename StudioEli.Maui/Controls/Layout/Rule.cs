// Depends on: nothing beyond the foundation.
namespace StudioEli;

public enum RuleTone
{
    /// <summary>line: the strongest rule, frames and dividers that structure a page.</summary>
    Line,
    /// <summary>rule: the default divider between rows and groups.</summary>
    Rule,
    /// <summary>rule-faint: quiet separation inside a group.</summary>
    Faint,
}

/// <summary>
/// Rule is a 1 px divider (K02). With Animate it draws in once when it appears: scaleX 0 → 1 from the start
/// edge over dur-6 with ease-snap (the draw primitive); under reduced motion it is simply there.
/// </summary>
public class Rule : Box
{
    public static readonly BindableProperty ToneProperty = BindableProperty.Create(
        nameof(Tone), typeof(RuleTone), typeof(Rule), RuleTone.Rule, propertyChanged: (b, _, _) => ((Rule)b).Update());
    public static readonly BindableProperty IsVerticalProperty = BindableProperty.Create(
        nameof(IsVertical), typeof(bool), typeof(Rule), false, propertyChanged: (b, _, _) => ((Rule)b).Update());
    public static readonly BindableProperty AnimateProperty = BindableProperty.Create(nameof(Animate), typeof(bool), typeof(Rule), false);

    public RuleTone Tone { get => (RuleTone)GetValue(ToneProperty); set => SetValue(ToneProperty, value); }
    /// <summary>A vertical rule that fills the height it is given.</summary>
    public bool IsVertical { get => (bool)GetValue(IsVerticalProperty); set => SetValue(IsVerticalProperty, value); }
    /// <summary>Draws in once when loaded.</summary>
    public bool Animate { get => (bool)GetValue(AnimateProperty); set => SetValue(AnimateProperty, value); }

    public Rule()
    {
        AutomationProperties.SetIsInAccessibleTree(this, false);
        Update();
        Loaded += (_, _) => Draw();
        Unloaded += (_, _) => this.AbortAnimation("se-draw");
    }

    public Rule(RuleTone tone, bool vertical = false) : this()
    {
        Tone = tone;
        IsVertical = vertical;
    }

    void Update()
    {
        Ink = Tone switch
        {
            RuleTone.Line => Tokens.Key.Line,
            RuleTone.Faint => Tokens.Key.RuleFaint,
            _ => Tokens.Key.Rule,
        };
        WidthRequest = IsVertical ? Tokens.Stroke.Hairline : -1;
        HeightRequest = IsVertical ? -1 : Tokens.Stroke.Hairline;
    }

    void Draw()
    {
        if (!Animate) return;
        var rtl = (this as IView).FlowDirection == Microsoft.Maui.FlowDirection.RightToLeft;
        AnchorX = rtl ? 1 : 0;
        AnchorY = 0;
        Action<double> apply = IsVertical ? v => ScaleY = v : v => ScaleX = v;
        apply(0);
        Motion.Run(this, "se-draw", 0, 1, Tokens.Dur.D6, Tokens.Ease.Snap, apply);
    }
}
