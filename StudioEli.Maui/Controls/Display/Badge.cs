// Depends on: nothing beyond the foundation.
namespace StudioEli;

public enum BadgeTone
{
    Accent,
    /// <summary>The Extremo hot marker. Ink in the other families (shared/02).</summary>
    Hot,
    Ink,
    /// <summary>Overdue or failed counts.</summary>
    Error,
}

public enum BadgeKind
{
    /// <summary>Tone fill with on-fill text.</summary>
    Solid,
    /// <summary>1 px tone border with tone text: rail counts on dark chrome.</summary>
    Outline,
}

/// <summary>Badge carries a count on a rail item, tab or icon (K21). Square, at least 16 wide; hidden at zero.</summary>
public class Badge : ThemedView
{
    public static readonly BindableProperty CountProperty = Prop<Badge, int>(nameof(Count), 0);
    public static readonly BindableProperty MaximumProperty = Prop<Badge, int>(nameof(Maximum), 99);
    public static readonly BindableProperty ToneProperty = Prop<Badge, BadgeTone>(nameof(Tone), BadgeTone.Accent);
    public static readonly BindableProperty KindProperty = Prop<Badge, BadgeKind>(nameof(Kind), BadgeKind.Solid);

    public int Count { get => (int)GetValue(CountProperty); set => SetValue(CountProperty, value); }
    /// <summary>Counts above it read 99+.</summary>
    public int Maximum { get => (int)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public BadgeTone Tone { get => (BadgeTone)GetValue(ToneProperty); set => SetValue(ToneProperty, value); }
    public BadgeKind Kind { get => (BadgeKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }

    readonly Panel _plate = new() { MinimumWidthRequest = 16, HeightRequest = 16, Padding = new Thickness(Tokens.Space.S4, 0) };
    readonly TextBlock _label = new(Tokens.Text.ExMeta.Tracked(0) with { Weight = 700, LineHeight = 1 })
    {
        HorizontalTextAlignment = TextAlignment.Center,
        HorizontalOptions = LayoutOptions.Center,
    };

    public Badge()
    {
        _plate.Content = _label;
        Content = _plate;
        HorizontalOptions = LayoutOptions.Start;
        VerticalOptions = LayoutOptions.Center;
        Ready();
    }

    protected override void Restyle()
    {
        var p = Palette;
        var tone = Tone switch
        {
            BadgeTone.Hot when p.IsExtremo => Tokens.Key.Hot,
            BadgeTone.Hot or BadgeTone.Ink => Tokens.Key.Ink,
            BadgeTone.Error => Kind == BadgeKind.Solid ? Tokens.Key.StatusError : Tokens.Key.StatusErrorText,
            _ => Kind == BadgeKind.Solid ? Tokens.Key.Accent : Tokens.Key.AccentText,
        };
        var onFill = tone is Tokens.Key.Ink or Tokens.Key.StatusError ? Tokens.Key.Bg : Tokens.Key.OnAccent;
        var solid = Kind == BadgeKind.Solid;

        _plate.IsVisible = Count > 0;
        _label.Text = Count > Maximum ? $"{Maximum}+" : Count.ToString(System.Globalization.CultureInfo.CurrentCulture);
        _plate.FillInk = solid ? tone : null;
        _plate.StrokeInk = tone;
        _label.Ink = solid ? onFill : tone;
        SemanticProperties.SetDescription(this, Count > 0 ? _label.Text : "");
    }
}
