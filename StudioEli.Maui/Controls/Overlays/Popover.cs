// Depends on: Controls/Overlays/OverlayHost.cs, Controls/Inputs/KeyInput.cs
namespace StudioEli;

/// <summary>
/// Popover shows content anchored to a view (prefab §5): bg fill, 1 px line (Extremo accent-text), no arrow,
/// 4 px from the anchor, shadow-dialog where the theme has one. It opens in the window's OverlayHost.
/// The owning control keeps keyboard focus and handles keys; Esc closes it.
/// </summary>
public class Popover : BindableObject
{
    public static readonly BindableProperty IsOpenProperty = BindableProperty.Create(
        nameof(IsOpen), typeof(bool), typeof(Popover), false, BindingMode.TwoWay, propertyChanged: (b, _, n) => ((Popover)b).Toggle((bool)n));
    public static readonly BindableProperty ContentProperty = BindableProperty.Create(
        nameof(Content), typeof(View), typeof(Popover), null, propertyChanged: (b, _, n) => ((Popover)b)._frame.Content = (View?)n);
    public static readonly BindableProperty AnchorProperty = BindableProperty.Create(nameof(Anchor), typeof(View), typeof(Popover));
    public static readonly BindableProperty PlacementProperty = BindableProperty.Create(nameof(Placement), typeof(Placement), typeof(Popover), Placement.Bottom);
    public static readonly BindableProperty MatchAnchorWidthProperty = BindableProperty.Create(nameof(MatchAnchorWidth), typeof(bool), typeof(Popover), false);
    public static readonly BindableProperty IsLightDismissProperty = BindableProperty.Create(nameof(IsLightDismiss), typeof(bool), typeof(Popover), true);

    /// <summary>Opens and closes the popover. Without an OverlayHost in the window it stays closed.</summary>
    public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public View? Content { get => (View?)GetValue(ContentProperty); set => SetValue(ContentProperty, value); }
    /// <summary>The view the popover is placed against.</summary>
    public View? Anchor { get => (View?)GetValue(AnchorProperty); set => SetValue(AnchorProperty, value); }
    public Placement Placement { get => (Placement)GetValue(PlacementProperty); set => SetValue(PlacementProperty, value); }
    /// <summary>At least as wide as the anchor: dropdown and combobox lists.</summary>
    public bool MatchAnchorWidth { get => (bool)GetValue(MatchAnchorWidthProperty); set => SetValue(MatchAnchorWidthProperty, value); }
    /// <summary>A press outside closes it. Tooltips and hover cards turn this off.</summary>
    public bool IsLightDismiss { get => (bool)GetValue(IsLightDismissProperty); set => SetValue(IsLightDismissProperty, value); }

    public event EventHandler? Opened;
    public event EventHandler? Closed;

    readonly PopoverFrame _frame = new();
    OverlayHost? _host;

    public Popover()
    {
        KeyInput.Attach(_frame, k =>
        {
            if (k.Key != KeyName.Escape) return false;
            IsOpen = false;
            return true;
        });
    }

    /// <summary>The bordered frame the content sits in. Set its padding or width limits here.</summary>
    public Border Frame => _frame;

    void Toggle(bool open)
    {
        if (open)
        {
            _host = OverlayHost.For(Anchor);
            if (_host is null || Anchor is null)
            {
                IsOpen = false;
                return;
            }
            _frame.Opacity = 0;
            _host.ShowAnchored(_frame, Anchor, Placement, Tokens.Space.S4, MatchAnchorWidth, IsLightDismiss, () => IsOpen = false);
            Motion.Run(_frame, "se-popover", 0, 1, Motion.Reduced ? 100 : Tokens.Dur.D2, Easing.Linear, v => _frame.Opacity = v,
                keepUnderReducedMotion: true);
            Opened?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            _frame.AbortAnimation("se-popover");
            _host?.CloseAnchored(_frame);
            _host = null;
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Re-places the open popover, for an anchor that moved.</summary>
    public void Reposition() => _host?.Reposition(_frame);

    /// <summary>bg fill, line or accent-text stroke by family, shadow-dialog.</summary>
    sealed class PopoverFrame : Panel, IThemed
    {
        public PopoverFrame()
        {
            FillInk = Tokens.Key.Bg;
            ApplyTheme(Themed.GetPalette(this));
        }

        public new void ApplyTheme(Palette palette)
        {
            StrokeInk = palette.IsExtremo ? Tokens.Key.AccentText : Tokens.Key.Line;
            if (Tokens.Shadows.Dialog(palette) is { } shadow) Shadow = shadow;
            else ClearValue(ShadowProperty);
            base.ApplyTheme(palette);
        }
    }
}
