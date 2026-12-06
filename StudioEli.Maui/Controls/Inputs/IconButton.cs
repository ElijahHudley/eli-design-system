// Depends on: Controls/Inputs/KeyInput.cs, Controls/Inputs/Symbol.cs
namespace StudioEli;

/// <summary>
/// IconButton is a square icon-only action (K04, C-02), 26 to 64 on a side with a 44 hit area on touch.
/// Label is required: it is the spoken name. IsToggled is the pressed state of a toggle (accent-text border
/// and glyph); IsFilled is the accent-filled primary; Badge is a 13 px accent square at the corner.
/// </summary>
public class IconButton : Pressable
{
    public static readonly BindableProperty IconProperty = Prop<IconButton, IconKind>(nameof(Icon), IconKind.More);
    public static readonly BindableProperty SymbolProperty = Prop<IconButton, SymbolKind?>(nameof(Symbol), null);
    public static readonly BindableProperty LabelProperty = Prop<IconButton, string>(nameof(Label), "");
    public static readonly BindableProperty SizeProperty = Prop<IconButton, double>(nameof(Size), 34d);
    public static readonly BindableProperty IsToggledProperty = Prop<IconButton, bool>(nameof(IsToggled), false, BindingMode.TwoWay);
    public static readonly BindableProperty IsFilledProperty = Prop<IconButton, bool>(nameof(IsFilled), false);
    public static readonly BindableProperty BadgeProperty = Prop<IconButton, string?>(nameof(Badge), null);
    public static readonly BindableProperty IsFramedProperty = Prop<IconButton, bool>(nameof(IsFramed), true);

    /// <summary>One of the 27 Extremo icons.</summary>
    public IconKind Icon { get => (IconKind)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    /// <summary>An interface mark (chevron, plus, close, calendar) that replaces Icon when set.</summary>
    public SymbolKind? Symbol { get => (SymbolKind?)GetValue(SymbolProperty); set => SetValue(SymbolProperty, value); }
    /// <summary>The spoken name. Required: the control has no visible text.</summary>
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>Side of the square, 26 to 64.</summary>
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    /// <summary>The pressed state of a toggle button, such as shuffle on. Named so it does not hide Pressable's press state.</summary>
    public bool IsToggled { get => (bool)GetValue(IsToggledProperty); set => SetValue(IsToggledProperty, value); }
    public bool IsFilled { get => (bool)GetValue(IsFilledProperty); set => SetValue(IsFilledProperty, value); }
    /// <summary>A short count or mark in the corner badge, such as 1 for repeat-one.</summary>
    public string? Badge { get => (string?)GetValue(BadgeProperty); set => SetValue(BadgeProperty, value); }
    /// <summary>False drops the frame: an icon in a toolbar or a field.</summary>
    public bool IsFramed { get => (bool)GetValue(IsFramedProperty); set => SetValue(IsFramedProperty, value); }
    /// <summary>When true a press flips IsToggled.</summary>
    public bool TogglesOnClick { get; set; }

    readonly Panel _frame = new() { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    readonly Icon _icon = new();
    readonly Symbol _symbol = new() { IsVisible = false };
    readonly Panel _badge = new() { WidthRequest = 13, HeightRequest = 13, StrokeThickness = 0, HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Start, InputTransparent = true };
    readonly TextBlock _badgeText = new(Tokens.Text.ExLabel.Tracked(0), Tokens.Key.OnAccent) { HorizontalTextAlignment = TextAlignment.Center, HorizontalOptions = LayoutOptions.Center };
    readonly FocusRing _ring = new();

    public IconButton()
    {
        _frame.Content = new Grid { Children = { _icon, _symbol } };
        _badge.Content = _badgeText;
        AutomationProperties.SetIsInAccessibleTree(_badge, false);
        var box = new Grid { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, Children = { _frame, _badge, _ring } };
        Content = box;
        HorizontalOptions = VerticalOptions = LayoutOptions.Center;
        TouchTarget(width: true);
        KeyInput.AttachActivation(this, _ring);
        Ready();
    }

    public IconButton(IconKind icon, string label) : this()
    {
        Icon = icon;
        Label = label;
    }

    public IconButton(SymbolKind symbol, string label) : this()
    {
        Symbol = symbol;
        Label = label;
    }

    protected override void OnClicked()
    {
        if (TogglesOnClick) IsToggled = !IsToggled;
    }

    protected override void OnInteraction(bool pressChanged, bool hoverChanged) => Feedback(_frame, icon: true);

    protected override void Restyle()
    {
        var size = Math.Clamp(Size, 26, 64);
        _frame.WidthRequest = _frame.HeightRequest = size;
        var glyph = size >= 56 ? 22 : size >= 40 ? Tokens.Sizes.IconL : size >= 32 ? Tokens.Sizes.IconM : Tokens.Sizes.IconS;
        _icon.Kind = Icon;
        _icon.Size = glyph;
        _icon.IsVisible = Symbol is null;
        _symbol.IsVisible = Symbol is not null;
        if (Symbol is { } s) _symbol.Kind = s;
        _symbol.Size = glyph - 2;

        string ink;
        if (!IsEnabled)
        {
            _frame.FillInk = null;
            _frame.StrokeInk = Tokens.Key.Rule;
            ink = Tokens.Key.InkFaint;
        }
        else if (IsFilled)
        {
            _frame.FillInk = _frame.StrokeInk = Tokens.Key.Accent;
            ink = Tokens.Key.OnAccent;
        }
        else
        {
            _frame.FillInk = IsHovered ? Tokens.Key.Surface : null;
            _frame.StrokeInk = IsToggled ? Tokens.Key.AccentText : IsHovered ? Tokens.Key.Line : Tokens.Key.Rule;
            ink = IsToggled ? Tokens.Key.AccentText : IsHovered ? Tokens.Key.Ink : Tokens.Key.InkMuted;
        }
        if (!IsFramed)
        {
            _frame.StrokeInk = null;
            if (!IsFilled) _frame.FillInk = null;
        }
        _icon.Ink = _symbol.Ink = ink;

        _badge.IsVisible = !string.IsNullOrEmpty(Badge);
        _badge.FillInk = Tokens.Key.Accent;
        _badge.StrokeInk = null;
        _badge.TranslationX = 4;
        _badge.TranslationY = -4;
        _badgeText.Text = Badge;

        SemanticProperties.SetDescription(this, string.IsNullOrEmpty(Badge) ? Label : $"{Label}, {Badge}");
        SemanticProperties.SetHint(this, TogglesOnClick || IsToggled ? IsToggled ? "On" : "Off" : "");
    }
}
