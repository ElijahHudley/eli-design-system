// Depends on: Controls/Overlays/OverlayHost.cs
using System.Runtime.CompilerServices;

namespace StudioEli;

/// <summary>KeyHint is the small bordered cap that names a shortcut (K26): Mono 10, 1 px frame.</summary>
public class KeyHint : ThemedView
{
    public static readonly BindableProperty TextProperty = Prop<KeyHint, string>(nameof(Text), "");
    public static readonly BindableProperty InkProperty = Prop<KeyHint, string>(nameof(Ink), Tokens.Key.InkMuted);
    public static readonly BindableProperty FrameInkProperty = Prop<KeyHint, string>(nameof(FrameInk), Tokens.Key.Rule);

    /// <summary>The shortcut as the platform writes it, such as ⌘K or Ctrl+K.</summary>
    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    /// <summary>Colour token of the text. Rows that invert on highlight pass their foreground here.</summary>
    public string Ink { get => (string)GetValue(InkProperty); set => SetValue(InkProperty, value); }
    /// <summary>Colour token of the frame.</summary>
    public string FrameInk { get => (string)GetValue(FrameInkProperty); set => SetValue(FrameInkProperty, value); }

    readonly Panel _frame = new() { Padding = new Thickness(Tokens.Space.S4, 0), MinimumWidthRequest = 18, HeightRequest = 18 };
    readonly TextBlock _label = new(Tokens.Text.Meta with { Tracking = 0, LineHeight = 1 }) { HorizontalTextAlignment = TextAlignment.Center };

    public KeyHint()
    {
        _frame.Content = _label;
        Content = _frame;
        HorizontalOptions = LayoutOptions.Start;
        VerticalOptions = LayoutOptions.Center;
        Ready();
    }

    public KeyHint(string text) : this() => Text = text;

    protected override void Restyle()
    {
        _label.Text = Text;
        _label.Ink = IsEnabled ? Ink : Tokens.Key.InkFaint;
        _frame.StrokeInk = FrameInk;
        SemanticProperties.SetDescription(this, Text);
    }
}

/// <summary>
/// Tooltip names a control on pointer hover (after 500 ms) and on keyboard focus of text inputs (K26).
/// Never on touch, and never the only way to reach information: the text is also set as the semantic hint.
/// <code>Tooltip.SetText(button, "Export"); Tooltip.SetShortcut(button, "⌘E");</code>
/// </summary>
public static class Tooltip
{
    public static readonly BindableProperty TextProperty = BindableProperty.CreateAttached(
        "Text", typeof(string), typeof(Tooltip), null, propertyChanged: (b, _, _) => Hook((View)b));
    public static readonly BindableProperty ShortcutProperty = BindableProperty.CreateAttached(
        "Shortcut", typeof(string), typeof(Tooltip), null, propertyChanged: (b, _, _) => Hook((View)b));

    public static string? GetText(BindableObject view) => (string?)view.GetValue(TextProperty);
    public static void SetText(BindableObject view, string? value) => view.SetValue(TextProperty, value);
    public static string? GetShortcut(BindableObject view) => (string?)view.GetValue(ShortcutProperty);
    public static void SetShortcut(BindableObject view, string? value) => view.SetValue(ShortcutProperty, value);

    /// <summary>Hover delay before a tooltip shows.</summary>
    public const int Delay = 500;

    sealed class State
    {
        public int Version;
        public Panel? Frame;
        public OverlayHost? Host;
    }

    static readonly ConditionalWeakTable<View, State> States = new();

    static void Hook(View view)
    {
        if (States.TryGetValue(view, out _))
        {
            UpdateHint(view);
            return;
        }
        var state = new State();
        States.Add(view, state);

        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) => Schedule(view, state);
        pointer.PointerExited += (_, _) => Hide(state);
        pointer.PointerPressed += (_, _) => Hide(state);
        view.GestureRecognizers.Add(pointer);
        view.Focused += (_, _) => Show(view, state);
        view.Unfocused += (_, _) => Hide(state);
        view.Unloaded += (_, _) => Hide(state);
        UpdateHint(view);
    }

    static void UpdateHint(View view)
    {
        if (string.IsNullOrEmpty(SemanticProperties.GetHint(view)) && GetText(view) is { Length: > 0 } text)
            SemanticProperties.SetHint(view, text);
    }

    static void Schedule(View view, State state)
    {
        if (Platform.IsTouch) return;
        var version = ++state.Version;
        view.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(Delay), () =>
        {
            if (state.Version == version) Show(view, state);
        });
    }

    static void Show(View view, State state)
    {
        if (Platform.IsTouch || state.Frame is not null || string.IsNullOrEmpty(GetText(view))) return;
        var host = OverlayHost.For(view);
        if (host is null) return;

        var row = new HorizontalStackLayout { Spacing = Tokens.Space.S8 };
        row.Add(new TextBlock(Tokens.Text.Label with { Tracking = 0 }, Tokens.Key.Bg, GetText(view)));
        if (GetShortcut(view) is { Length: > 0 } shortcut)
            row.Add(new KeyHint(shortcut) { Ink = Tokens.Key.InverseMuted, FrameInk = Tokens.Key.InverseRule });
        var frame = new Panel { FillInk = Tokens.Key.InverseBg, StrokeInk = null, StrokeThickness = 0, Padding = new Thickness(Tokens.Space.S8, Tokens.Space.S4), Content = row, InputTransparent = true };
        AutomationProperties.SetIsInAccessibleTree(frame, false);
        state.Frame = frame;
        state.Host = host;
        host.ShowAnchored(frame, view, Placement.Top, Tokens.Space.S4, false, false, () => Hide(state));
    }

    static void Hide(State state)
    {
        state.Version++;
        if (state.Frame is { } frame) state.Host?.CloseAnchored(frame);
        state.Frame = null;
        state.Host = null;
    }
}
