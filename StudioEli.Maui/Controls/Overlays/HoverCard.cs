// Depends on: Controls/Overlays/Popover.cs, Controls/Overlays/OverlayHost.cs, Controls/Inputs/KeyInput.cs
namespace StudioEli;

/// <summary>
/// HoverCard previews non-essential content for its child (04b): after 300 ms of pointer hover or on keyboard
/// focus, and on long press on touch. It is never the only way to reach the information it shows.
/// </summary>
public class HoverCard : ThemedView
{
    public static readonly BindableProperty ChildProperty = Prop<HoverCard, View?>(nameof(Child), null, changed: (h, _, n) => h._slot.Content = n);
    public static readonly BindableProperty CardProperty = Prop<HoverCard, View?>(nameof(Card), null);
    public static readonly BindableProperty PlacementProperty = Prop<HoverCard, Placement>(nameof(Placement), Placement.Bottom);

    /// <summary>The trigger: a name, a thumbnail, a link.</summary>
    public View? Child { get => (View?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }
    /// <summary>The preview shown in the popover.</summary>
    public View? Card { get => (View?)GetValue(CardProperty); set => SetValue(CardProperty, value); }
    public Placement Placement { get => (Placement)GetValue(PlacementProperty); set => SetValue(PlacementProperty, value); }

    /// <summary>Pointer hover before the card opens.</summary>
    public const int OpenDelay = 300;
    /// <summary>Grace period for moving the pointer from the trigger onto the card.</summary>
    public const int CloseDelay = 200;

    readonly ContentView _slot = new();
    readonly FocusRing _ring = new();
    readonly Popover _popover = new();
    readonly ContentView _cardSlot = new() { Padding = Tokens.Space.S14, MaximumWidthRequest = 320 };
    bool _overTrigger, _overCard;
    int _version;

    public HoverCard()
    {
        _popover.Content = _cardSlot;
        _popover.Anchor = _slot;

        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) =>
        {
            _overTrigger = true;
            Schedule(open: true, OpenDelay);
        };
        pointer.PointerExited += (_, _) =>
        {
            _overTrigger = false;
            Schedule(open: false, CloseDelay);
        };
        GestureRecognizers.Add(pointer);

        var cardPointer = new PointerGestureRecognizer();
        cardPointer.PointerEntered += (_, _) => _overCard = true;
        cardPointer.PointerExited += (_, _) =>
        {
            _overCard = false;
            Schedule(open: false, CloseDelay);
        };
        _popover.Frame.GestureRecognizers.Add(cardPointer);

        var longPress = new LongPressGestureRecognizer();
        longPress.LongPressed += (_, _) => Show(lightDismiss: true);
        GestureRecognizers.Add(longPress);

        Content = new Grid { Children = { _slot, _ring } };
        HorizontalOptions = LayoutOptions.Start;
        KeyInput.Attach(this, k =>
        {
            if (k.Key != KeyName.Escape || !_popover.IsOpen) return false;
            _popover.IsOpen = false;
            return true;
        }, focused =>
        {
            _ring.Update(focused);
            if (focused && KeyInput.LastInputWasKeyboard) Show(lightDismiss: false);
            else if (!focused) _popover.IsOpen = false;
        });
        Unloaded += (_, _) => _popover.IsOpen = false;
        Ready();
    }

    void Schedule(bool open, int delay)
    {
        if (Platform.IsTouch) return;
        var version = ++_version;
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(delay), () =>
        {
            if (version != _version) return;
            if (open && _overTrigger) Show(lightDismiss: false);
            else if (!open && !_overTrigger && !_overCard) _popover.IsOpen = false;
        });
    }

    void Show(bool lightDismiss)
    {
        if (_popover.IsOpen || Card is null || !IsEnabled) return;
        _cardSlot.Content = Card;
        _popover.Placement = Placement;
        _popover.IsLightDismiss = lightDismiss;
        _popover.IsOpen = true;
    }

    protected override void Restyle() => _cardSlot.Padding = Palette.IsExtremo ? Tokens.Space.S12 : Tokens.Space.S14;
}
