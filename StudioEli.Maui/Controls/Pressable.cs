using System.Windows.Input;

namespace StudioEli;

/// <summary>Base for anything that is pressed: one hit target, hover and press state, a command and a Clicked event.</summary>
public abstract class Pressable : ThemedView
{
    public static readonly BindableProperty CommandProperty = BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(Pressable));
    public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(nameof(CommandParameter), typeof(object), typeof(Pressable));

    public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }
    public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }

    public event EventHandler? Clicked;

    protected bool IsPressed { get; private set; }
    protected bool IsHovered { get; private set; }

    protected Pressable()
    {
        BackgroundColor = Colors.Transparent;

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            if (!IsEnabled) return;
            OnClicked();
            Clicked?.Invoke(this, EventArgs.Empty);
            if (Command?.CanExecute(CommandParameter) == true) Command.Execute(CommandParameter);
        };
        GestureRecognizers.Add(tap);

        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) => SetState(hovered: true, IsPressed);
        pointer.PointerExited += (_, _) => SetState(hovered: false, pressed: false);
        pointer.PointerPressed += (_, _) => SetState(IsHovered, pressed: true);
        pointer.PointerReleased += (_, _) => SetState(IsHovered, pressed: false);
        GestureRecognizers.Add(pointer);
    }

    void SetState(bool hovered, bool pressed)
    {
        if (!IsEnabled) hovered = pressed = false;
        if (hovered == IsHovered && pressed == IsPressed) return;
        var pressChanged = pressed != IsPressed;
        var hoverChanged = hovered != IsHovered;
        IsHovered = hovered;
        IsPressed = pressed;
        OnInteraction(pressChanged, hoverChanged);
        Refresh();
    }

    protected virtual void OnClicked() { }

    /// <summary>Called when hover or press changes, before Restyle. Run transforms here.</summary>
    protected virtual void OnInteraction(bool pressChanged, bool hoverChanged) { }

    /// <summary>
    /// The family's press and hover feedback on <paramref name="target"/>. STUDIO ELI families move 2 px down
    /// over dur-1. Extremo scales to .92 (icon .88) over dur-press and hovers at 1.03 (icon 1.07).
    /// </summary>
    protected void Feedback(VisualElement target, bool icon = false)
    {
        if (Palette.IsExtremo)
        {
            var to = IsPressed ? (icon ? .88 : .92) : IsHovered ? (icon ? 1.07 : 1.03) : 1;
            var ms = IsPressed ? Tokens.Dur.Press : IsHovered ? Tokens.Dur.Hover : Tokens.Dur.Release;
            Motion.Run(target, "se-press", target.Scale, to, ms, Tokens.Ease.Standard, v => target.Scale = v, extremo: true);
        }
        else
        {
            Motion.Run(target, "se-press", target.TranslationY, IsPressed ? 2 : 0, Tokens.Dur.D1, Tokens.Ease.Out, v => target.TranslationY = v);
        }
    }

    /// <summary>Pads the hit area to 44 on touch while the visible box keeps its size.</summary>
    protected void TouchTarget(bool width = false)
    {
        if (!Platform.IsTouch) return;
        MinimumHeightRequest = Tokens.Sizes.Touch;
        if (width) MinimumWidthRequest = Tokens.Sizes.Touch;
    }
}
