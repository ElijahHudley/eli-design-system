// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>Where an anchored overlay opens relative to its anchor. It flips to the opposite side when it does not fit.</summary>
public enum Placement
{
    Bottom,
    Top,
    End,
    Start,
}

/// <summary>
/// The layer popovers, menus and dialogs open in. Put one last in the page's root grid, as with ToastHost;
/// touches pass through it while nothing is open. Controls find the host of their own window.
/// </summary>
public class OverlayHost : Grid, IThemed
{
    const double EdgeMargin = Tokens.Space.S8;

    sealed record Anchored(View Frame, VisualElement Anchor, Placement Placement, double Offset, bool MatchWidth, bool LightDismiss, Action Dismiss);

    static readonly List<WeakReference<OverlayHost>> Hosts = [];

    readonly Grid _modal = new() { InputTransparent = true, CascadeInputTransparent = false };
    readonly Grid _anchoredLayer = new() { InputTransparent = true, CascadeInputTransparent = false };
    readonly ContentView _dismiss = new() { BackgroundColor = Colors.Transparent, IsVisible = false };
    readonly List<Anchored> _anchored = [];
    readonly List<View> _modals = [];
    readonly Dictionary<VisualElement, bool> _excluded = [];

    public OverlayHost()
    {
        InputTransparent = true;
        CascadeInputTransparent = false;
        AutomationProperties.SetIsInAccessibleTree(_dismiss, false);

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => DismissTop();
        _dismiss.GestureRecognizers.Add(tap);
        var secondary = new TapGestureRecognizer { Buttons = ButtonsMask.Secondary };
        secondary.Tapped += (_, _) => DismissTop();
        _dismiss.GestureRecognizers.Add(secondary);

        _anchoredLayer.Add(_dismiss);
        Children.Add(_modal);
        Children.Add(_anchoredLayer);
        Themed.Attach(this);

        Loaded += (_, _) => Hosts.Add(new WeakReference<OverlayHost>(this));
        Unloaded += (_, _) => Hosts.RemoveAll(w => !w.TryGetTarget(out var h) || h == this);
        SizeChanged += (_, _) =>
        {
            foreach (var entry in _anchored) Place(entry);
        };
    }

    public void ApplyTheme(Palette palette) { }

    /// <summary>True while a dialog or sheet from this host is open.</summary>
    public bool HasModal => _modals.Count > 0;

    /// <summary>The host in the same window as <paramref name="element"/>, or the last one loaded.</summary>
    public static OverlayHost? For(Element? element)
    {
        Window? window = null;
        for (var e = element; e is not null && window is null; e = e.Parent)
            window = (e as VisualElement)?.Window ?? e as Window;

        OverlayHost? fallback = null;
        for (var i = Hosts.Count - 1; i >= 0; i--)
        {
            if (!Hosts[i].TryGetTarget(out var host)) continue;
            if (window is null || host.Window == window) return host;
            fallback ??= host;
        }
        return fallback;
    }

    // ------------------------------------------------------------------ anchored

    internal void ShowAnchored(View frame, VisualElement anchor, Placement placement, double offset, bool matchWidth, bool lightDismiss, Action dismiss)
    {
        CloseAnchored(frame);
        var entry = new Anchored(frame, anchor, placement, offset, matchWidth, lightDismiss, dismiss);
        frame.HorizontalOptions = LayoutOptions.Start;
        frame.VerticalOptions = LayoutOptions.Start;
        frame.SizeChanged += OnFrameSized;
        _anchored.Add(entry);
        _anchoredLayer.Add(frame);
        UpdateDismiss();
        Place(entry);
    }

    internal void CloseAnchored(View frame)
    {
        var index = _anchored.FindIndex(a => a.Frame == frame);
        if (index < 0) return;
        _anchored.RemoveAt(index);
        frame.SizeChanged -= OnFrameSized;
        _anchoredLayer.Remove(frame);
        UpdateDismiss();
    }

    /// <summary>Recomputes the position of an open anchored overlay after its anchor moved.</summary>
    internal void Reposition(View frame)
    {
        if (_anchored.Find(a => a.Frame == frame) is { } entry) Place(entry);
    }

    void OnFrameSized(object? sender, EventArgs e)
    {
        if (_anchored.Find(a => a.Frame == sender) is { } entry) Place(entry);
    }

    void UpdateDismiss() => _dismiss.IsVisible = _anchored.Exists(a => a.LightDismiss);

    void DismissTop()
    {
        KeyInput.PointerUsed();
        for (var i = _anchored.Count - 1; i >= 0; i--)
        {
            if (!_anchored[i].LightDismiss) continue;
            _anchored[i].Dismiss();
            return;
        }
    }

    /// <summary>Closes every light-dismiss overlay; used when a modal opens.</summary>
    internal void DismissAll()
    {
        foreach (var entry in _anchored.ToArray())
            if (entry.LightDismiss) entry.Dismiss();
    }

    void Place(Anchored entry)
    {
        if (Width <= 0 || Height <= 0) return;
        var a = BoundsOf(entry.Anchor);
        var frame = entry.Frame;
        var rtl = (this as IView).FlowDirection == Microsoft.Maui.FlowDirection.RightToLeft;

        if (entry.MatchWidth) frame.MinimumWidthRequest = a.Width;
        frame.MaximumHeightRequest = double.PositiveInfinity;
        var maxWidth = Math.Max(0, Width - 2 * EdgeMargin);
        var size = frame.Measure(maxWidth, double.PositiveInfinity);
        var w = Math.Min(Math.Max(size.Width, entry.MatchWidth ? a.Width : 0), maxWidth);
        var h = size.Height;

        double x, y;
        var vertical = entry.Placement is Placement.Bottom or Placement.Top;
        if (vertical)
        {
            var below = Height - EdgeMargin - (a.Bottom + entry.Offset);
            var above = a.Top - entry.Offset - EdgeMargin;
            var down = entry.Placement == Placement.Bottom ? below >= h || below >= above : !(above >= h || above >= below);
            var room = down ? below : above;
            if (h > room)
            {
                h = Math.Max(Tokens.Sizes.Row, room);
                frame.MaximumHeightRequest = h;
            }
            y = down ? a.Bottom + entry.Offset : a.Top - entry.Offset - h;
            x = rtl ? a.Right - w : a.Left;
        }
        else
        {
            var end = Width - EdgeMargin - (a.Right + entry.Offset);
            var start = a.Left - entry.Offset - EdgeMargin;
            var toEnd = (entry.Placement == Placement.End) != rtl ? end >= w || end >= start : !(start >= w || start >= end);
            x = toEnd ? a.Right + entry.Offset : a.Left - entry.Offset - w;
            y = a.Top;
        }

        frame.WidthRequest = w;
        frame.TranslationX = Math.Clamp(x, EdgeMargin, Math.Max(EdgeMargin, Width - EdgeMargin - w));
        frame.TranslationY = Math.Clamp(y, EdgeMargin, Math.Max(EdgeMargin, Height - EdgeMargin - h));
    }

    /// <summary>The bounds of <paramref name="view"/> in this host's coordinates, through translations and scroll offsets.</summary>
    public Rect BoundsOf(VisualElement view)
    {
        var o = Origin(view);
        var h = Origin(this);
        return new Rect(o.X - h.X, o.Y - h.Y, view.Width, view.Height);
    }

    static Point Origin(VisualElement view)
    {
        double x = 0, y = 0;
        for (Element? e = view; e is VisualElement v and not Page; e = e.Parent)
        {
            x += v.X + v.TranslationX;
            y += v.Y + v.TranslationY;
            if (v.Parent is ScrollView scroll)
            {
                x -= scroll.ScrollX;
                y -= scroll.ScrollY;
            }
        }
        return new Point(x, y);
    }

    // ------------------------------------------------------------------ modal

    internal void ShowModal(View layer)
    {
        DismissAll();
        if (_modals.Count == 0) HideBackground(true);
        _modals.Add(layer);
        _modal.Add(layer);
    }

    internal void CloseModal(View layer)
    {
        if (!_modals.Remove(layer)) return;
        _modal.Remove(layer);
        if (_modals.Count == 0) HideBackground(false);
    }

    /// <summary>Removes the page content behind a modal from the accessibility tree, and puts it back.</summary>
    void HideBackground(bool hide)
    {
        if (Parent is not Layout layout) return;
        if (hide)
        {
            foreach (var child in layout.Children)
            {
                if (child is not VisualElement v || v == this) continue;
                _excluded[v] = AutomationProperties.GetExcludedWithChildren(v) ?? false;
                AutomationProperties.SetExcludedWithChildren(v, true);
            }
        }
        else
        {
            foreach (var (v, was) in _excluded) AutomationProperties.SetExcludedWithChildren(v, was);
            _excluded.Clear();
        }
    }
}
