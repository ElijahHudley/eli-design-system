// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// AccentSwatch offers one accent in an accent picker (K37): a solid square of the colour, its name and hex under it.
/// The selected swatch takes a 2 px ink ring offset by 2 and settles with ease-pop (the one place ease-pop is used,
/// STUDIO ELI families only; Extremo snaps). The colour is the consumer's data, not a token.
/// </summary>
public class AccentSwatch : Pressable
{
    public static readonly BindableProperty ColorProperty = Prop<AccentSwatch, Color?>(nameof(Color), null);
    public static readonly BindableProperty NameProperty = Prop<AccentSwatch, string?>(nameof(Name), null);
    public static readonly BindableProperty IsSelectedProperty = Prop<AccentSwatch, bool>(nameof(IsSelected), false,
        changed: (s, o, n) => { if (n && !o) s.Pop(); });
    public static readonly BindableProperty SizeProperty = Prop<AccentSwatch, double>(nameof(Size), 44d);

    public Color? Color { get => (Color?)GetValue(ColorProperty); set => SetValue(ColorProperty, value); }
    /// <summary>SIGNAL, CIRCUIT.</summary>
    public string? Name { get => (string?)GetValue(NameProperty); set => SetValue(NameProperty, value); }
    public bool IsSelected { get => (bool)GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    readonly Panel _ring = new() { StrokeThickness = Tokens.Stroke.FocusRing, Padding = 2 };
    readonly BoxView _chip = new() { CornerRadius = 0 };
    readonly TextBlock _name = new(Tokens.Text.Meta);
    readonly TextBlock _hex = new(Tokens.Text.Meta.Tracked(.08), Tokens.Key.InkFaint);

    public AccentSwatch()
    {
        _ring.Content = _chip;
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { _ring, _name, _hex } };
        HorizontalOptions = LayoutOptions.Start;
        Ready();
    }

    /// <summary>Picking a swatch selects it; a radio group of swatches is the consumer's to keep.</summary>
    protected override void OnClicked() => IsSelected = true;

    protected override void OnInteraction(bool pressChanged, bool hoverChanged)
    {
        if (pressChanged) Feedback(_ring);
    }

    void Pop()
    {
        if (Palette.IsExtremo) return;
        _ring.Scale = .9;
        Motion.Run(_ring, "se-swatch", .9, 1, Tokens.Dur.D4, Tokens.Ease.Pop, v => _ring.Scale = v);
    }

    protected override void Restyle()
    {
        _chip.WidthRequest = _chip.HeightRequest = Size;
        _chip.Color = Color ?? Palette.Accent;
        _ring.StrokeInk = IsSelected ? Tokens.Key.Ink : IsHovered ? Tokens.Key.Rule : null;
        _name.Text = Name;
        _name.Ink = IsSelected ? Tokens.Key.Ink : Tokens.Key.InkMuted;
        var hex = Color?.ToHex();
        _hex.Text = hex;
        SemanticProperties.SetDescription(this, Name ?? hex ?? "");
        SemanticProperties.SetHint(this, IsSelected ? "Selected" : "");
    }
}
