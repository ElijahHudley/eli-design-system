// Depends on: nothing beyond the foundation.
using System.Runtime.CompilerServices;

namespace StudioEli;

/// <summary>The keys the controls react to. Any other key arrives as Other with its text.</summary>
public enum KeyName
{
    Other,
    Left,
    Right,
    Up,
    Down,
    Home,
    End,
    PageUp,
    PageDown,
    Enter,
    Space,
    Escape,
    Tab,
    Backspace,
    Delete,
}

/// <summary>One key press. Command is Cmd on Apple platforms and Ctrl on Windows.</summary>
public readonly record struct KeyPress(KeyName Key, string Text, bool Shift, bool Alt, bool Command)
{
    /// <summary>The single character typed, or null for a named key or a chord.</summary>
    public char? Char => Key == KeyName.Other && !Command && Text.Length == 1 ? Text[0] : null;
}

/// <summary>
/// Keyboard input for controls that are not text fields. MAUI has no cross-platform key event, so this hooks the
/// platform view: a focusable responder on iOS and Mac Catalyst, KeyDown on Windows. Android is not hooked.
/// </summary>
public static class KeyInput
{
    sealed class Hook
    {
        public required WeakReference<View> View { get; init; }
        public required Func<KeyPress, bool> OnKey { get; init; }
        public Action<bool>? OnFocus { get; init; }
        public bool IsFocused { get; set; }
        public bool Retired { get; set; }
#if IOS || MACCATALYST
        public KeyCatcher? Catcher { get; set; }
#elif WINDOWS
        public Microsoft.UI.Xaml.UIElement? Element { get; set; }
#endif

        public bool Key(KeyPress press)
        {
            LastInputWasKeyboard = true;
            if (!View.TryGetTarget(out var v)) return false;
            if (v.IsEnabled && !v.InputTransparent && OnKey(press)) return true;
#if IOS || MACCATALYST
            // The catcher is a leaf subview, so UIKit never passes an unhandled key to a hooked ancestor (a dialog
            // around a focused button must still get Esc). Walk the MAUI parents instead. Windows routes KeyDown
            // up the visual tree by itself.
            for (var parent = v.Parent; parent is not null; parent = parent.Parent)
            {
                if (parent is View owner && Hooks.TryGetValue(owner, out var hook) && !hook.Retired)
                    return hook.Key(press);
            }
#endif
            return false;
        }

        public void Focus(bool focused)
        {
            if (focused == IsFocused) return;
            IsFocused = focused;
            OnFocus?.Invoke(focused);
        }
    }

    static readonly ConditionalWeakTable<View, Hook> Hooks = new();

    /// <summary>
    /// True after a key press, false after a pointer press. Focus rings show only while this is true,
    /// so a click never leaves a ring behind.
    /// </summary>
    public static bool LastInputWasKeyboard { get; private set; }

    /// <summary>Raised when keyboard focus moves between hooked views.</summary>
    public static event EventHandler? ModalityChanged;

    /// <summary>Call from a pointer or touch handler.</summary>
    public static void PointerUsed()
    {
        if (!LastInputWasKeyboard) return;
        LastInputWasKeyboard = false;
        ModalityChanged?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>
    /// Makes <paramref name="view"/> a keyboard target. <paramref name="onKey"/> returns true when it handled the key.
    /// <paramref name="onFocus"/> reports keyboard focus entering and leaving.
    /// </summary>
    public static void Attach(View view, Func<KeyPress, bool> onKey, Action<bool>? onFocus = null)
    {
        // A second Attach replaces the first: an owner such as a group can take over a child's keys.
        if (Hooks.TryGetValue(view, out var previous))
        {
            previous.Retired = true;
            Uninstall(previous);
        }
        var hook = new Hook { View = new WeakReference<View>(view), OnKey = onKey, OnFocus = onFocus };
        Hooks.AddOrUpdate(view, hook);
        view.HandlerChanging += (_, _) => Uninstall(hook);
        view.HandlerChanged += (_, _) =>
        {
            if (!hook.Retired) Install(view, hook);
        };
        if (view.Handler is not null) Install(view, hook);
    }

    /// <summary>Moves keyboard focus to a hooked view. Returns false where the platform has no hook.</summary>
    public static bool Focus(View view)
    {
        if (!Hooks.TryGetValue(view, out var hook)) return false;
#if IOS || MACCATALYST
        return hook.Catcher?.BecomeFirstResponder() == true;
#elif WINDOWS
        return hook.Element?.Focus(Microsoft.UI.Xaml.FocusState.Programmatic) == true;
#else
        return false;
#endif
    }

    /// <summary>True while the hooked view holds keyboard focus.</summary>
    public static bool HasFocus(View view) => Hooks.TryGetValue(view, out var hook) && hook.IsFocused;

    /// <summary>
    /// Makes a Pressable operable from the keyboard: Enter and Space activate it through its own tap path, so
    /// Clicked and Command fire exactly as for a press. The ring follows keyboard focus.
    /// </summary>
    public static void AttachActivation(Pressable view, FocusRing ring, Func<KeyPress, bool>? otherKeys = null)
    {
        Attach(view, k =>
        {
            if (k.Key is KeyName.Enter or KeyName.Space && !k.Command)
            {
                Activate(view);
                return true;
            }
            return otherKeys?.Invoke(k) ?? false;
        }, ring.Update);
        AddPointerReset(view);
    }

    /// <summary>Raises the view's single tap as if it were pressed.</summary>
    public static void Activate(View view)
    {
        foreach (var g in view.GestureRecognizers)
        {
            if (g is TapGestureRecognizer { NumberOfTapsRequired: 1 } tap && tap.Buttons.HasFlag(ButtonsMask.Primary))
            {
                tap.SendTapped(view, null);
                return;
            }
        }
    }

    /// <summary>A pointer press on <paramref name="view"/> switches modality back to pointer and takes keyboard focus.</summary>
    public static void AddPointerReset(View view)
    {
        var pointer = new PointerGestureRecognizer();
        pointer.PointerPressed += (_, _) =>
        {
            PointerUsed();
            // On touch a press must not pull focus out of a text field and close the soft keyboard.
            if (!Platform.IsTouch) Focus(view);
        };
        view.GestureRecognizers.Add(pointer);
    }

    static void Install(View view, Hook hook)
    {
        Uninstall(hook);
#if IOS || MACCATALYST
        if (view.Handler?.PlatformView is not UIKit.UIView platform) return;
        var catcher = new KeyCatcher(hook) { Frame = new CoreGraphics.CGRect(0, 0, 1, 1) };
        platform.AddSubview(catcher);
        hook.Catcher = catcher;
#elif WINDOWS
        if (view.Handler?.PlatformView is not Microsoft.UI.Xaml.UIElement element) return;
        element.IsTabStop = true;
        element.KeyDown += OnWindowsKey;
        element.GotFocus += OnWindowsFocus;
        element.LostFocus += OnWindowsBlur;
        hook.Element = element;
        WindowsHooks.AddOrUpdate(element, hook);
#endif
    }

    static void Uninstall(Hook hook)
    {
        hook.Focus(false);
#if IOS || MACCATALYST
        hook.Catcher?.RemoveFromSuperview();
        hook.Catcher = null;
#elif WINDOWS
        if (hook.Element is { } element)
        {
            element.KeyDown -= OnWindowsKey;
            element.GotFocus -= OnWindowsFocus;
            element.LostFocus -= OnWindowsBlur;
            WindowsHooks.Remove(element);
        }
        hook.Element = null;
#endif
    }

#if IOS || MACCATALYST
    /// <summary>A one-point responder inside the control's platform view that takes key presses while first responder.</summary>
    sealed class KeyCatcher : UIKit.UIView
    {
        readonly Hook _hook;

        public KeyCatcher(Hook hook)
        {
            _hook = hook;
            BackgroundColor = UIKit.UIColor.Clear;
            if (OperatingSystem.IsIOSVersionAtLeast(15) || OperatingSystem.IsMacCatalystVersionAtLeast(15)) FocusEffect = null;
        }

        public override bool CanBecomeFirstResponder => true;
        public override bool CanBecomeFocused => true;

        public override bool BecomeFirstResponder()
        {
            var ok = base.BecomeFirstResponder();
            if (ok) _hook.Focus(true);
            return ok;
        }

        public override bool ResignFirstResponder()
        {
            var ok = base.ResignFirstResponder();
            if (ok) _hook.Focus(false);
            return ok;
        }

        public override void DidUpdateFocus(UIKit.UIFocusUpdateContext context, UIKit.UIFocusAnimationCoordinator coordinator)
        {
            base.DidUpdateFocus(context, coordinator);
            if (context.NextFocusedView == this && !IsFirstResponder)
            {
                LastInputWasKeyboard = true;
                BecomeFirstResponder();
            }
        }

        public override void PressesBegan(Foundation.NSSet<UIKit.UIPress> presses, UIKit.UIPressesEvent evt)
        {
            var handled = false;
            foreach (var press in presses)
            {
                if (press.Key is not { } key) continue;
                var flags = key.ModifierFlags;
                var name = key.KeyCode switch
                {
                    UIKit.UIKeyboardHidUsage.KeyboardLeftArrow => KeyName.Left,
                    UIKit.UIKeyboardHidUsage.KeyboardRightArrow => KeyName.Right,
                    UIKit.UIKeyboardHidUsage.KeyboardUpArrow => KeyName.Up,
                    UIKit.UIKeyboardHidUsage.KeyboardDownArrow => KeyName.Down,
                    UIKit.UIKeyboardHidUsage.KeyboardHome => KeyName.Home,
                    UIKit.UIKeyboardHidUsage.KeyboardEnd => KeyName.End,
                    UIKit.UIKeyboardHidUsage.KeyboardPageUp => KeyName.PageUp,
                    UIKit.UIKeyboardHidUsage.KeyboardPageDown => KeyName.PageDown,
                    UIKit.UIKeyboardHidUsage.KeyboardReturnOrEnter or UIKit.UIKeyboardHidUsage.KeypadEnter => KeyName.Enter,
                    UIKit.UIKeyboardHidUsage.KeyboardSpacebar => KeyName.Space,
                    UIKit.UIKeyboardHidUsage.KeyboardEscape => KeyName.Escape,
                    UIKit.UIKeyboardHidUsage.KeyboardTab => KeyName.Tab,
                    UIKit.UIKeyboardHidUsage.KeyboardDeleteOrBackspace => KeyName.Backspace,
                    UIKit.UIKeyboardHidUsage.KeyboardDeleteForward => KeyName.Delete,
                    _ => KeyName.Other,
                };
                var press1 = new KeyPress(name, key.CharactersIgnoringModifiers ?? "",
                    flags.HasFlag(UIKit.UIKeyModifierFlags.Shift),
                    flags.HasFlag(UIKit.UIKeyModifierFlags.Alternate),
                    flags.HasFlag(UIKit.UIKeyModifierFlags.Command) || flags.HasFlag(UIKit.UIKeyModifierFlags.Control));
                if (_hook.Key(press1)) handled = true;
            }
            if (!handled) base.PressesBegan(presses, evt);
        }
    }
#elif WINDOWS
    static readonly ConditionalWeakTable<Microsoft.UI.Xaml.UIElement, Hook> WindowsHooks = new();

    static bool Down(Windows.System.VirtualKey key) =>
        Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);

    static void OnWindowsKey(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
    {
        if (sender is not Microsoft.UI.Xaml.UIElement element || !WindowsHooks.TryGetValue(element, out var hook)) return;
        var k = e.Key;
        var name = k switch
        {
            Windows.System.VirtualKey.Left => KeyName.Left,
            Windows.System.VirtualKey.Right => KeyName.Right,
            Windows.System.VirtualKey.Up => KeyName.Up,
            Windows.System.VirtualKey.Down => KeyName.Down,
            Windows.System.VirtualKey.Home => KeyName.Home,
            Windows.System.VirtualKey.End => KeyName.End,
            Windows.System.VirtualKey.PageUp => KeyName.PageUp,
            Windows.System.VirtualKey.PageDown => KeyName.PageDown,
            Windows.System.VirtualKey.Enter => KeyName.Enter,
            Windows.System.VirtualKey.Space => KeyName.Space,
            Windows.System.VirtualKey.Escape => KeyName.Escape,
            Windows.System.VirtualKey.Tab => KeyName.Tab,
            Windows.System.VirtualKey.Back => KeyName.Backspace,
            Windows.System.VirtualKey.Delete => KeyName.Delete,
            _ => KeyName.Other,
        };
        var text = k switch
        {
            >= Windows.System.VirtualKey.Number0 and <= Windows.System.VirtualKey.Number9 => ((char)('0' + (k - Windows.System.VirtualKey.Number0))).ToString(),
            >= Windows.System.VirtualKey.NumberPad0 and <= Windows.System.VirtualKey.NumberPad9 => ((char)('0' + (k - Windows.System.VirtualKey.NumberPad0))).ToString(),
            >= Windows.System.VirtualKey.A and <= Windows.System.VirtualKey.Z => ((char)('a' + (k - Windows.System.VirtualKey.A))).ToString(),
            _ => "",
        };
        var press = new KeyPress(name, text, Down(Windows.System.VirtualKey.Shift), Down(Windows.System.VirtualKey.Menu), Down(Windows.System.VirtualKey.Control));
        if (hook.Key(press)) e.Handled = true;
    }

    static void OnWindowsFocus(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        if (sender is Microsoft.UI.Xaml.UIElement element && WindowsHooks.TryGetValue(element, out var hook)) hook.Focus(true);
    }

    static void OnWindowsBlur(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        if (sender is Microsoft.UI.Xaml.UIElement element && WindowsHooks.TryGetValue(element, out var hook)) hook.Focus(false);
    }
#endif
}

/// <summary>
/// The keyboard focus ring: accent-text, trait width and offset, drawn outside the frame. Shown only for keyboard focus.
/// Add it last to the control's root grid.
/// </summary>
public sealed class FocusRing : Panel
{
    bool _inside;

    public FocusRing()
    {
        StrokeInk = Tokens.Key.AccentText;
        FillInk = null;
        InputTransparent = true;
        IsVisible = false;
        AutomationProperties.SetIsInAccessibleTree(this, false);
    }

    /// <summary>Draws the ring inside the bounds instead of outside: calendar days and list cells.</summary>
    public bool IsInside
    {
        get => _inside;
        set
        {
            _inside = value;
            Update(IsVisible);
        }
    }

    /// <summary>Shows the ring when <paramref name="focused"/> is true and the last input came from the keyboard.</summary>
    public void Update(bool focused)
    {
        var p = Themed.GetPalette(this);
        var width = Tokens.Trait.FocusRingWidth(p);
        StrokeThickness = width;
        Margin = _inside ? new Thickness(0) : new Thickness(-(width + Tokens.Trait.FocusRingOffset(p)));
        IsVisible = focused && KeyInput.LastInputWasKeyboard;
    }
}
