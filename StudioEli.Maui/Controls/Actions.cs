// Depends on: Controls/Inputs/KeyInput.cs, Controls/Inputs/Symbol.cs
namespace StudioEli;

public enum ButtonKind
{
    /// <summary>1 px line border, transparent. The same look as ButtonVariant.Secondary.</summary>
    Ghost,
    /// <summary>Accent fill, on-accent text. One per view.</summary>
    Primary,
}

/// <summary>The six button variants (K03, C-01). Extremo "outline" is Secondary.</summary>
public enum ButtonVariant
{
    /// <summary>Accent fill, on-accent text. One per view.</summary>
    Primary,
    /// <summary>1 px line border, transparent, ink text.</summary>
    Secondary,
    /// <summary>1 px rule border, muted text: tertiary actions, skip.</summary>
    Ghost,
    /// <summary>Ink fill, bg text: on accent or hot slabs.</summary>
    Inverted,
    /// <summary>1 px line border, error text: destructive actions.</summary>
    Danger,
    /// <summary>No frame, accent-text label: inline actions such as SIGN IN.</summary>
    Text,
}

public enum ButtonSize
{
    /// <summary>Height from density: comfortable 52 (Extremo 44), compact 32 (STUDIO ELI primary 40).</summary>
    Auto,
    /// <summary>32.</summary>
    Sm,
    /// <summary>44.</summary>
    Md,
    /// <summary>52.</summary>
    Lg,
    /// <summary>64; 56 in Extremo (web CTA).</summary>
    Xl,
}

/// <summary>Button triggers one action; the label is a UPPERCASE verb in Mono 700.</summary>
public class Button : Pressable
{
    public static readonly BindableProperty TextProperty = Prop<Button, string>(nameof(Text), "");
    public static readonly BindableProperty VariantProperty = Prop<Button, ButtonVariant>(nameof(Variant), ButtonVariant.Secondary);
    public static readonly BindableProperty KindProperty = Prop<Button, ButtonKind>(nameof(Kind), ButtonKind.Ghost,
        changed: (b, _, n) => b.Variant = n == ButtonKind.Primary ? ButtonVariant.Primary : ButtonVariant.Secondary);
    public static readonly BindableProperty SizeProperty = Prop<Button, ButtonSize>(nameof(Size), ButtonSize.Auto);
    public static readonly BindableProperty DensityProperty = Prop<Button, Density>(nameof(Density), Density.Comfortable);
    public static readonly BindableProperty IconProperty = Prop<Button, IconKind?>(nameof(Icon), null);
    public static readonly BindableProperty TrailingArrowProperty = Prop<Button, bool>(nameof(TrailingArrow), false);
    public static readonly BindableProperty IsBusyProperty = Prop<Button, bool>(nameof(IsBusy), false);

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public ButtonVariant Variant { get => (ButtonVariant)GetValue(VariantProperty); set => SetValue(VariantProperty, value); }
    /// <summary>The first-pass two-way choice. Setting it sets Variant (Ghost → Secondary); Variant is the full set.</summary>
    public ButtonKind Kind { get => (ButtonKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }
    public ButtonSize Size { get => (ButtonSize)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }
    /// <summary>Leading icon, 12 to 13. Keep the label short when there is one.</summary>
    public IconKind? Icon { get => (IconKind?)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    /// <summary>A → after the label. In a stretched button the arrow sits at the trailing edge.</summary>
    public bool TrailingArrow { get => (bool)GetValue(TrailingArrowProperty); set => SetValue(TrailingArrowProperty, value); }
    /// <summary>Blocks activation and runs the indeterminate bar along the bottom edge. The label stays.</summary>
    /// <summary>The spoken name when the button has no Text, such as an icon-only chevron.</summary>
    public string? AccessibleName { get; set; }
    public bool IsBusy { get => (bool)GetValue(IsBusyProperty); set => SetValue(IsBusyProperty, value); }

    readonly Panel _frame = new();
    readonly Box _hover = new(Tokens.Key.Ink) { Opacity = 0 };
    readonly Icon _icon = new() { IsVisible = false };
    readonly TextBlock _label = new(Tokens.Text.Button) { HorizontalTextAlignment = TextAlignment.Center };
    readonly Symbol _arrow = new(SymbolKind.ArrowRight) { IsVisible = false };
    readonly Box _busy = new(Tokens.Key.AccentText) { HeightRequest = Tokens.Stroke.Indicator, VerticalOptions = LayoutOptions.End, HorizontalOptions = LayoutOptions.Start, IsVisible = false, InputTransparent = true };
    readonly Grid _row = new() { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)] };
    readonly FocusRing _ring = new();
    readonly VisibilityGate _gate;

    public Button()
    {
        _row.Add(_icon, 0);
        _row.Add(_label, 1);
        _row.Add(_arrow, 2);
        _frame.Content = new Grid { Children = { _hover, _row, _busy } };
        _frame.VerticalOptions = LayoutOptions.Center;
        Content = new Grid { Children = { _frame, _ring } };
        HorizontalOptions = LayoutOptions.Start;
        TouchTarget();
        KeyInput.AttachActivation(this, _ring);
        _gate = new VisibilityGate(this, _ => Refresh());
        Ready();
    }

    protected override void OnInteraction(bool pressChanged, bool hoverChanged) => Feedback(_frame);

    double FrameHeight(Palette p) => Size switch
    {
        ButtonSize.Sm => Tokens.Dens.ButtonCompact,
        ButtonSize.Md => Tokens.Sizes.Button,
        ButtonSize.Lg => Tokens.Sizes.ButtonL,
        ButtonSize.Xl => p.IsExtremo ? Tokens.Sizes.Cta : Tokens.Space.S64,
        _ when p.IsExtremo => Density == Density.Compact ? Tokens.Dens.ButtonCompact : Tokens.Sizes.Button,
        _ => Density == Density.Compact ? (Variant == ButtonVariant.Primary ? 40 : Tokens.Dens.ButtonCompact) : Tokens.Dens.ButtonComfortable,
    };

    /// <summary>Fill, stroke and label tokens for the variant at rest and hovered. Null fill or stroke is none.</summary>
    static (string? Fill, string? Stroke, string Ink, string? HoverFill, string HoverInk) Look(ButtonVariant variant, bool extremo) => variant switch
    {
        // primary-hover-bg / -fg: ink / bg in STUDIO ELI families; Extremo hovers by scale only.
        ButtonVariant.Primary => (Tokens.Key.Accent, Tokens.Key.Accent, Tokens.Key.OnAccent,
            extremo ? null : Tokens.Key.Ink, extremo ? Tokens.Key.OnAccent : Tokens.Key.Bg),
        ButtonVariant.Secondary => (null, Tokens.Key.Line, Tokens.Key.Ink,
            extremo ? Tokens.Key.Surface : Tokens.Key.Ink, extremo ? Tokens.Key.Ink : Tokens.Key.Bg),
        ButtonVariant.Ghost => (null, Tokens.Key.Rule, Tokens.Key.InkMuted,
            extremo ? Tokens.Key.Surface : Tokens.Key.Elevated, Tokens.Key.Ink),
        ButtonVariant.Inverted => (Tokens.Key.Ink, Tokens.Key.Ink, Tokens.Key.Bg,
            extremo ? null : Tokens.Key.Accent, extremo ? Tokens.Key.Bg : Tokens.Key.OnAccent),
        ButtonVariant.Danger => (null, Tokens.Key.Line, Tokens.Key.StatusErrorText,
            extremo ? Tokens.Key.Surface : Tokens.Key.StatusError, extremo ? Tokens.Key.StatusErrorText : Tokens.Key.Bg),
        _ => (null, null, Tokens.Key.AccentText, null, Tokens.Key.Ink),
    };

    protected override void Restyle()
    {
        var p = Palette;
        var compact = Density == Density.Compact || Size == ButtonSize.Sm;
        var text = Variant == ButtonVariant.Text;
        var look = Look(Variant, p.IsExtremo);

        _label.Text = Text;
        _label.Type = p.IsExtremo ? Tokens.Text.ExButton : compact ? Tokens.Text.Button.At(11) : Tokens.Text.Button;
        _label.HorizontalOptions = TrailingArrow ? LayoutOptions.Start : LayoutOptions.Center;
        var pad = text ? 0 : compact ? Tokens.Space.S16 : p.IsExtremo ? Tokens.Space.S18 : Tokens.Space.S24;
        _row.Padding = new Thickness(pad, 0);
        _row.ColumnSpacing = Icon is null && !TrailingArrow ? 0 : Tokens.Space.S10;
        _frame.HeightRequest = FrameHeight(p);

        _icon.IsVisible = Icon is not null;
        if (Icon is { } icon) _icon.Kind = icon;
        _icon.Size = compact ? Tokens.Sizes.IconS : 13;
        _arrow.IsVisible = TrailingArrow;
        _arrow.Size = compact ? 11 : 13;

        SemanticProperties.SetDescription(this, string.IsNullOrEmpty(Text) ? AccessibleName ?? Icon?.ToString() : Text);
        SemanticProperties.SetHint(this, IsBusy ? "Busy" : "");
        InputTransparent = IsBusy;

        var hovered = IsEnabled && !IsBusy && IsHovered && look.HoverFill is not null;
        var ink = !IsEnabled ? Tokens.Key.InkFaint : hovered || (IsHovered && text && IsEnabled) ? look.HoverInk : look.Ink;
        if (look.HoverFill is { } hoverFill) _hover.Ink = hoverFill;
        Motion.Run(_hover, "se-invert", _hover.Opacity, hovered ? 1 : 0, Tokens.Dur.D2, Easing.Linear, v => _hover.Opacity = v);

        _frame.FillInk = IsEnabled ? look.Fill : null;
        _frame.StrokeInk = text ? null : !IsEnabled ? Tokens.Key.Rule : hovered && look.HoverFill is { } h && h != Tokens.Key.Surface && h != Tokens.Key.Elevated ? h : look.Stroke;
        _frame.StrokeThickness = text ? 0 : Tokens.Stroke.Hairline;
        _label.Ink = _icon.Ink = _arrow.Ink = ink;

        _busy.Ink = Variant is ButtonVariant.Primary or ButtonVariant.Inverted ? look.Ink : Tokens.Key.AccentText;
        RunBusy(IsBusy && _gate.IsOpen && Handler is not null);
    }

    void RunBusy(bool run)
    {
        _busy.IsVisible = IsBusy;
        if (!run)
        {
            this.AbortAnimation("se-busy");
            _busy.TranslationX = 0;
            _busy.WidthRequest = Math.Max(0, _frame.Width * .34);
            return;
        }
        if (this.AnimationIsRunning("se-busy")) return;
        // The indeterminate primitive: a 34 % band crossing the edge. Functional progress, kept under reduced motion.
        new Animation(v =>
        {
            var w = _frame.Width;
            _busy.WidthRequest = w * .34;
            _busy.TranslationX = -w * .34 + v * w * 1.34;
        }, 0, 1, Easing.Linear).Commit(this, "se-busy", 16, 1200, repeat: () => IsBusy && _gate.IsOpen);
    }
}

public enum ChipKind
{
    /// <summary>1 px rule border.</summary>
    Outline,
    /// <summary>Surface fill, no border.</summary>
    Solid,
    /// <summary>Dashed rule border: an add or empty slot.</summary>
    Dashed,
}

/// <summary>Chip filters or selects a value from a short set. Selected takes the selected-bg trait: ink, or accent in Extremo.</summary>
public class Chip : Pressable
{
    public static readonly BindableProperty TextProperty = Prop<Chip, string>(nameof(Text), "");
    public static readonly BindableProperty IsSelectedProperty = Prop<Chip, bool>(nameof(IsSelected), false, BindingMode.TwoWay);
    public static readonly BindableProperty DensityProperty = Prop<Chip, Density>(nameof(Density), Density.Comfortable);
    public static readonly BindableProperty KindProperty = Prop<Chip, ChipKind>(nameof(Kind), ChipKind.Outline);
    public static readonly BindableProperty CountProperty = Prop<Chip, int?>(nameof(Count), null);

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public bool IsSelected { get => (bool)GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }
    public ChipKind Kind { get => (ChipKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }
    /// <summary>A count after the label, such as the number of items behind a filter.</summary>
    public int? Count { get => (int?)GetValue(CountProperty); set => SetValue(CountProperty, value); }
    /// <summary>When true a click flips IsSelected. Leave false when the owner holds the selected value.</summary>
    public bool TogglesOnClick { get; set; }

    readonly Panel _frame = new();
    readonly Box _fill = new(Tokens.Key.Ink) { Opacity = 0 };
    readonly TextBlock _label = new(Tokens.Text.Chip, Tokens.Key.InkDim);
    readonly TextBlock _count = new(Tokens.Text.Chip, Tokens.Key.InkFaint) { IsVisible = false };
    readonly FocusRing _ring = new();

    public Chip()
    {
        var row = new HorizontalStackLayout { Spacing = Tokens.Space.S6, Margin = new Thickness(Tokens.Space.S14, 0), HorizontalOptions = LayoutOptions.Center, Children = { _label, _count } };
        _frame.Content = new Grid { Children = { _fill, row } };
        _frame.VerticalOptions = LayoutOptions.Center;
        Content = new Grid { Children = { _frame, _ring } };
        HorizontalOptions = LayoutOptions.Start;
        TouchTarget();
        KeyInput.AttachActivation(this, _ring);
        Ready();
    }

    /// <summary>The chip's focus ring, for a group that takes over its keys.</summary>
    internal FocusRing Ring => _ring;

    protected override void OnClicked()
    {
        if (TogglesOnClick) IsSelected = !IsSelected;
    }

    protected override void OnInteraction(bool pressChanged, bool hoverChanged)
    {
        if (pressChanged || Palette.IsExtremo) Feedback(_frame);
    }

    protected override void Restyle()
    {
        var p = Palette;
        var selectedFg = Tokens.Trait.SelectedFg(p);
        _label.Text = Text;
        _count.Text = Count?.ToString(System.Globalization.CultureInfo.CurrentCulture);
        _count.IsVisible = Count is not null;
        _frame.HeightRequest = Density == Density.Compact ? Tokens.Dens.ChipCompact : Tokens.Dens.ChipComfortable;
        _frame.StrokeDashArray = Kind == ChipKind.Dashed && !IsSelected ? [3, 3] : null;
        _frame.StrokeThickness = Kind == ChipKind.Solid && !IsSelected ? 0 : Tokens.Stroke.Hairline;
        _frame.StrokeInk = !IsEnabled ? Tokens.Key.Rule : IsSelected ? Tokens.Trait.SelectedBg(p) : Tokens.Key.Rule;
        _frame.FillInk = !IsEnabled ? null : !IsSelected && IsHovered ? Tokens.Key.Elevated : Kind == ChipKind.Solid ? Tokens.Key.Surface : null;
        _fill.Ink = Tokens.Trait.SelectedBg(p);
        _label.Ink = !IsEnabled ? Tokens.Key.InkFaint : IsSelected ? selectedFg : Tokens.Key.InkDim;
        _count.Ink = !IsEnabled ? Tokens.Key.InkFaint : IsSelected ? selectedFg : Tokens.Key.InkFaint;
        Motion.Run(_fill, "se-select", _fill.Opacity, IsSelected && IsEnabled ? 1 : 0, Tokens.Dur.D2, Easing.Linear, v => _fill.Opacity = v);
        SemanticProperties.SetDescription(this, Count is null ? Text : $"{Text}, {Count}");
        SemanticProperties.SetHint(this, IsSelected ? "Selected" : "");
    }
}

/// <summary>TransportButton is the square icon button and the play control (C-02).</summary>
public class TransportButton : Pressable
{
    public static readonly BindableProperty IconProperty = Prop<TransportButton, IconKind>(nameof(Icon), IconKind.Play);
    public static readonly BindableProperty SizeProperty = Prop<TransportButton, double>(nameof(Size), 42d);
    public static readonly BindableProperty IconSizeProperty = Prop<TransportButton, double>(nameof(IconSize), 0d);
    public static readonly BindableProperty IsActiveProperty = Prop<TransportButton, bool>(nameof(IsActive), false);
    public static readonly BindableProperty IsFilledProperty = Prop<TransportButton, bool>(nameof(IsFilled), false);
    public static readonly BindableProperty IsPlayingProperty = Prop<TransportButton, bool>(nameof(IsPlaying), false);

    public IconKind Icon { get => (IconKind)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    /// <summary>Box size. Large transport 42 / 48 / 64 / 48 / 42; medium 28 / 32 / 40 / 32 / 28.</summary>
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    /// <summary>Glyph size, or 0 to take it from the box size.</summary>
    public double IconSize { get => (double)GetValue(IconSizeProperty); set => SetValue(IconSizeProperty, value); }
    /// <summary>Active state such as shuffle or repeat on: accent-text border and glyph.</summary>
    public bool IsActive { get => (bool)GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }
    /// <summary>The filled primary: accent fill, black glyph.</summary>
    public bool IsFilled { get => (bool)GetValue(IsFilledProperty); set => SetValue(IsFilledProperty, value); }
    /// <summary>Runs the ping while true. Filled buttons only.</summary>
    public bool IsPlaying { get => (bool)GetValue(IsPlayingProperty); set => SetValue(IsPlayingProperty, value); }

    readonly Panel _frame = new() { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    readonly Panel _ping = new() { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, Opacity = 0, InputTransparent = true };
    readonly Icon _icon = new();
    readonly FocusRing _ring = new();

    public TransportButton()
    {
        _frame.Content = _icon;
        var box = new Grid { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, Children = { _frame, _ring } };
        Content = new Grid { Children = { _ping, box } };
        HorizontalOptions = VerticalOptions = LayoutOptions.Center;
        TouchTarget(width: true);
        KeyInput.AttachActivation(this, _ring);
        Loaded += (_, _) => Refresh();
        Unloaded += (_, _) => this.AbortAnimation("se-ping");
        Ready();
    }

    protected override void OnInteraction(bool pressChanged, bool hoverChanged)
    {
        Feedback(_frame);
        if (pressChanged && Palette.IsExtremo)
            Motion.Run(_icon, "se-icon", _icon.Scale, IsPressed ? .88 / .92 : 1, IsPressed ? Tokens.Dur.Press : Tokens.Dur.Release,
                Tokens.Ease.Standard, v => _icon.Scale = v, extremo: true);
    }

    protected override void Restyle()
    {
        var p = Palette;
        _frame.WidthRequest = _frame.HeightRequest = _ping.WidthRequest = _ping.HeightRequest = Size;
        _icon.Kind = Icon;
        _icon.Size = IconSize > 0 ? IconSize : Size >= 56 ? 22 : Size >= 40 ? Tokens.Sizes.IconL : Size >= 32 ? Tokens.Sizes.IconM : Tokens.Sizes.IconS;
        SemanticProperties.SetDescription(this, Icon.ToString());

        if (!IsEnabled)
        {
            _frame.FillInk = null;
            _frame.StrokeInk = Tokens.Key.Rule;
            _icon.Ink = Tokens.Key.InkFaint;
        }
        else if (IsFilled)
        {
            _frame.FillInk = _frame.StrokeInk = Tokens.Key.Accent;
            _icon.Ink = Tokens.Key.OnAccent;
        }
        else
        {
            _frame.FillInk = null;
            _frame.StrokeInk = IsActive ? Tokens.Key.AccentText : Tokens.Key.Rule;
            _icon.Ink = IsActive ? Tokens.Key.AccentText : Tokens.Key.InkMuted;
        }

        _ping.StrokeInk = Tokens.Key.Accent;
        var ping = IsEnabled && IsFilled && IsPlaying && !Motion.Reduced && Handler is not null;
        if (ping && !this.AnimationIsRunning("se-ping"))
        {
            new Animation(v =>
            {
                _ping.Scale = 1 + .55 * v;
                _ping.Opacity = .6 * (1 - v);
            }, 0, 1, Tokens.Ease.Standard).Commit(this, "se-ping", 16, Motion.Ms(Tokens.Dur.Ping, extremo: true), repeat: () => true);
        }
        else if (!ping)
        {
            this.AbortAnimation("se-ping");
            _ping.Opacity = 0;
        }
    }
}
