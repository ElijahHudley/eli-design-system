namespace StudioEli;

public enum Status
{
    /// <summary>LIVE, SYNCED, DONE.</summary>
    Live,
    Pending,
    /// <summary>Indexing, offline volume.</summary>
    Warn,
    /// <summary>Reject, failed, overdue.</summary>
    Error,
}

static class StatusExtensions
{
    public static string Key(this Status status) => status switch
    {
        Status.Live => Tokens.Key.StatusLive,
        Status.Pending => Tokens.Key.StatusPending,
        Status.Warn => Tokens.Key.StatusWarn,
        _ => Tokens.Key.StatusError,
    };
}

/// <summary>StatusChip states the condition of a thing. The label carries the meaning; the 8 px marker is secondary.</summary>
public class StatusChip : ThemedView
{
    public static readonly BindableProperty TextProperty = Prop<StatusChip, string>(nameof(Text), "");
    public static readonly BindableProperty StatusProperty = Prop<StatusChip, Status>(nameof(Status), Status.Live);
    public static readonly BindableProperty PulsesProperty = Prop<StatusChip, bool>(nameof(Pulses), false);

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public Status Status { get => (Status)GetValue(StatusProperty); set => SetValue(StatusProperty, value); }
    /// <summary>Pulses the marker. Public surfaces only; off under reduced motion.</summary>
    public bool Pulses { get => (bool)GetValue(PulsesProperty); set => SetValue(PulsesProperty, value); }

    readonly Box _marker = new() { WidthRequest = 8, HeightRequest = 8, VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _label = new(Tokens.Text.Chip);

    public StatusChip()
    {
        Content = new Panel
        {
            HeightRequest = Tokens.Dens.ChipCompact,
            Padding = new Thickness(Tokens.Space.S10, 0),
            Content = new HorizontalStackLayout { Spacing = Tokens.Space.S8, Children = { _marker, _label } },
        };
        HorizontalOptions = LayoutOptions.Start;
        Loaded += (_, _) => Refresh();
        Unloaded += (_, _) => this.AbortAnimation("se-pulse");
        Ready();
    }

    protected override void Restyle()
    {
        _label.Text = Text;
        _marker.Ink = Status.Key();
        SemanticProperties.SetDescription(this, Text);

        var pulse = Pulses && !Motion.Reduced && Handler is not null;
        if (pulse && !this.AnimationIsRunning("se-pulse"))
            new Animation(v => _marker.Opacity = 1 - .65 * Math.Sin(Math.PI * v), 0, 1).Commit(this, "se-pulse", 16, 1600, Easing.Linear, repeat: () => true);
        else if (!pulse)
        {
            this.AbortAnimation("se-pulse");
            _marker.Opacity = 1;
        }
    }
}

public enum ToastKind
{
    /// <summary>Confirms an action. Dismisses by itself.</summary>
    Info,
    /// <summary>Reports a failure. Stays until dismissed.</summary>
    Error,
}

/// <summary>Toast confirms an action or reports a failure without moving focus. Show it through a ToastHost.</summary>
public class Toast : Pressable
{
    public static readonly BindableProperty TextProperty = Prop<Toast, string>(nameof(Text), "");
    public static readonly BindableProperty KindProperty = Prop<Toast, ToastKind>(nameof(Kind), ToastKind.Info);
    public static readonly BindableProperty ActionTextProperty = Prop<Toast, string?>(nameof(ActionText), null);

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public ToastKind Kind { get => (ToastKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }
    /// <summary>The one action, a verb: UNDO, RETRY.</summary>
    public string? ActionText { get => (string?)GetValue(ActionTextProperty); set => SetValue(ActionTextProperty, value); }

    public event EventHandler? ActionClicked;

    static readonly TextStyle ToastType = Tokens.Text.BodyS.Tracked(.14) with { LineHeight = 1.3 };

    readonly Box _edge = new() { WidthRequest = Tokens.Stroke.Indicator, HorizontalOptions = LayoutOptions.Start };
    readonly TextBlock _text = new(ToastType, Tokens.Key.Bg);
    readonly TextBlock _action = new(ToastType, Tokens.Key.AccentOnInverse);
    readonly Cell _actionCell;
    readonly Grid _row;

    public Toast()
    {
        _text.Wrapping();
        _actionCell = new Cell(_action) { MinimumHeightRequest = Tokens.Sizes.Touch };
        _actionCell.Clicked += (_, _) => ActionClicked?.Invoke(this, EventArgs.Empty);
        _row = new Grid
        {
            ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)],
            ColumnSpacing = Tokens.Space.S16,
            Padding = new Thickness(Tokens.Space.S16 + Tokens.Stroke.Indicator, Tokens.Space.S4, Tokens.Space.S16, Tokens.Space.S4),
        };
        _row.Add(_text, 0);
        _row.Add(_actionCell, 1);
        Content = new Grid { Children = { _row, _edge } };
        Ready();
    }

    protected override void Restyle()
    {
        BackgroundColor = Palette.InverseBg;
        _text.Text = Text;
        _edge.Ink = Kind == ToastKind.Error ? Tokens.Key.StatusError : Tokens.Key.StatusLive;
        _action.Text = ActionText;
        _actionCell.IsVisible = !string.IsNullOrEmpty(ActionText);
        _row.MinimumHeightRequest = Tokens.Sizes.Touch;
        SemanticProperties.SetDescription(this, Text);
        if (_actionCell.IsVisible) SemanticProperties.SetDescription(_actionCell, ActionText);
    }
}

/// <summary>
/// The layer toasts appear in. Put one last in the page's root grid; it lets touches through everywhere else.
/// </summary>
public class ToastHost : Grid, IThemed
{
    readonly VerticalStackLayout _stack = new()
    {
        Spacing = Tokens.Space.S8,
        VerticalOptions = LayoutOptions.End,
        HorizontalOptions = LayoutOptions.Center,
        MaximumWidthRequest = 420,
        Margin = new Thickness(Tokens.Space.S16),
    };

    public ToastHost()
    {
        InputTransparent = true;
        CascadeInputTransparent = false;
        _stack.InputTransparent = true;
        _stack.CascadeInputTransparent = false;
        Children.Add(_stack);
        Themed.Attach(this);
    }

    public void ApplyTheme(Palette palette) { }

    /// <summary>Shows a toast. Info dismisses after 4 s; errors stay until pressed.</summary>
    public Toast Show(string text, ToastKind kind = ToastKind.Info, string? action = null, Action? onAction = null)
    {
        var extremo = Themed.GetPalette(this).IsExtremo;
        var toast = new Toast { Text = text, Kind = kind, ActionText = action, Opacity = 0, TranslationY = 12, WidthRequest = Math.Min(420, Math.Max(240, Width - 2 * Tokens.Space.S16)) };
        toast.Clicked += (_, _) => Dismiss(toast);
        toast.ActionClicked += (_, _) =>
        {
            onAction?.Invoke();
            Dismiss(toast);
        };
        _stack.Add(toast);

        var enter = extremo ? Tokens.Dur.Toast : Tokens.Dur.D4;
        Motion.Run(toast, "se-toast", 0, 1, Motion.Reduced ? Math.Min(enter, 120) : enter, extremo ? Tokens.Ease.Standard : Tokens.Ease.Out, v =>
        {
            toast.Opacity = v;
            toast.TranslationY = Motion.Reduced ? 0 : 12 * (1 - v);
        }, extremo, keepUnderReducedMotion: true);

        // Polite for confirmations; errors are announced the same way and stay on screen.
        SemanticScreenReader.Announce(text);

        if (kind == ToastKind.Info)
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(extremo ? 1600 * Motion.Speed : 4000), () => Dismiss(toast));
        return toast;
    }

    public void Dismiss(Toast toast)
    {
        if (!_stack.Contains(toast) || toast.InputTransparent) return;
        toast.InputTransparent = true;
        Motion.Run(toast, "se-toast", toast.Opacity, 0, Motion.Reduced ? 120 : Tokens.Dur.D3, Easing.Linear, v => toast.Opacity = v,
            keepUnderReducedMotion: true, finished: () => _stack.Remove(toast));
    }
}

/// <summary>
/// BottomSheet is the touch overlay for choices and actions (C-10). At 720 and wider it is a centred panel.
/// Put it last in the page's root grid so it covers the screen.
/// </summary>
public class BottomSheet : ThemedView
{
    public static readonly BindableProperty IsOpenProperty = Prop<BottomSheet, bool>(nameof(IsOpen), false, BindingMode.TwoWay,
        changed: (s, _, n) => s.Animate(n));
    public static readonly BindableProperty TitleProperty = Prop<BottomSheet, string?>(nameof(Title), null);
    public static readonly BindableProperty ChildProperty = Prop<BottomSheet, View?>(nameof(Child), null,
        changed: (s, _, n) => s._slot.Content = n);

    public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>The sheet's content: SheetRow items, a form, a picker.</summary>
    public View? Child { get => (View?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }

    public event EventHandler? Opened;
    public event EventHandler? Closed;

    readonly BoxView _scrim = new() { Color = Colors.Black, Opacity = 0 };
    readonly Panel _panel = new() { StrokeThickness = 0 };
    readonly Box _topEdge = new(Tokens.Key.AccentText) { HeightRequest = Tokens.Stroke.Hairline, VerticalOptions = LayoutOptions.Start };
    readonly TextBlock _title = new(Tokens.Text.ExLabel, Tokens.Key.InkFaint) { Margin = new Thickness(0, 0, 0, Tokens.Space.S8) };
    readonly ContentView _slot = new();
    bool _wide;

    public BottomSheet()
    {
        IsVisible = false;
        var close = new TapGestureRecognizer();
        close.Tapped += (_, _) => IsOpen = false;
        _scrim.GestureRecognizers.Add(close);

        var body = new VerticalStackLayout { Padding = Tokens.Space.S14, Children = { _title, _slot } };
        _panel.Content = new Grid { Children = { body, _topEdge } };

        var drag = new PanGestureRecognizer();
        drag.PanUpdated += OnDrag;
        _panel.GestureRecognizers.Add(drag);

        Content = new Grid { Children = { _scrim, _panel } };
        SizeChanged += (_, _) => Refresh();
        Ready();
    }

    double ScrimOpacity => _wide ? .5 : .55;
    double Travel => Math.Max(_panel.Height, 120);

    void OnDrag(object? sender, PanUpdatedEventArgs e)
    {
        if (_wide || !IsOpen) return;
        switch (e.StatusType)
        {
            case GestureStatus.Running:
                _panel.TranslationY = Math.Max(0, e.TotalY);
                break;
            case GestureStatus.Completed or GestureStatus.Canceled:
                if (_panel.TranslationY > Math.Min(96, Travel / 3)) IsOpen = false;
                else Motion.Run(_panel, "se-sheet", _panel.TranslationY, 0, Tokens.Dur.D3, Tokens.Ease.Standard, v => _panel.TranslationY = v);
                break;
        }
    }

    void Animate(bool open)
    {
        var reduced = Motion.Reduced;
        var fade = _wide || reduced;
        if (open)
        {
            IsVisible = true;
            _panel.Opacity = fade ? 0 : 1;
            _panel.TranslationY = fade ? 0 : Travel;
            // The panel has no height until its first layout: start from below the screen.
            if (!fade && _panel.Height <= 0) _panel.TranslationY = Math.Max(Height, 400);
            Motion.Run(_scrim, "se-scrim", _scrim.Opacity, ScrimOpacity, reduced ? 200 : 350, Tokens.Ease.In, v => _scrim.Opacity = v, extremo: true, keepUnderReducedMotion: true);
            Motion.Run(_panel, "se-sheet", 0, 1, reduced ? 200 : Tokens.Dur.SheetOpen, Tokens.Ease.Standard, v =>
            {
                if (fade) _panel.Opacity = v;
                else _panel.TranslationY = (1 - v) * Travel;
            }, extremo: true, keepUnderReducedMotion: true, finished: () => Opened?.Invoke(this, EventArgs.Empty));
        }
        else
        {
            var from = _panel.TranslationY;
            Motion.Run(_scrim, "se-scrim", _scrim.Opacity, 0, reduced ? 200 : Tokens.Dur.SheetClose, Easing.Linear, v => _scrim.Opacity = v, extremo: true, keepUnderReducedMotion: true);
            Motion.Run(_panel, "se-sheet", 0, 1, reduced ? 200 : Tokens.Dur.SheetClose, Tokens.Ease.Standard, v =>
            {
                if (fade) _panel.Opacity = 1 - v;
                else _panel.TranslationY = from + (Travel - from) * v;
            }, extremo: true, keepUnderReducedMotion: true, finished: () =>
            {
                IsVisible = false;
                Closed?.Invoke(this, EventArgs.Empty);
            });
        }
    }

    protected override void Restyle()
    {
        _wide = Width >= Tokens.Bp.Compact;
        _title.Text = Title;
        _title.IsVisible = !string.IsNullOrEmpty(Title);
        _panel.FillInk = Tokens.Key.Bg;
        _panel.StrokeInk = Tokens.Key.AccentText;
        _panel.StrokeThickness = _wide ? Tokens.Stroke.Hairline : 0;
        _topEdge.IsVisible = !_wide;
        _panel.VerticalOptions = _wide ? LayoutOptions.Center : LayoutOptions.End;
        _panel.HorizontalOptions = _wide ? LayoutOptions.Center : LayoutOptions.Fill;
        _panel.WidthRequest = _wide ? Math.Clamp(Width * .4, 420, 520) : -1;
        if (IsOpen) _scrim.Opacity = ScrimOpacity;
    }
}

/// <summary>One choice in a BottomSheet: a UPPERCASE label on a rule, 44 high.</summary>
public class SheetRow : Pressable
{
    public static readonly BindableProperty TextProperty = Prop<SheetRow, string>(nameof(Text), "");

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }

    readonly TextBlock _label = new(Tokens.Text.ExButton.Tracked(.14));

    public SheetRow()
    {
        Content = new Grid { HeightRequest = Tokens.Sizes.Row, Children = { _label, Box.HRule() } };
        Ready();
    }

    public SheetRow(string text, Action? onClick = null) : this()
    {
        Text = text;
        if (onClick is not null) Clicked += (_, _) => onClick();
    }

    protected override void Restyle()
    {
        _label.Text = Text;
        _label.Ink = IsEnabled ? Tokens.Key.Ink : Tokens.Key.InkFaint;
        BackgroundColor = IsHovered ? Palette.Surface : Colors.Transparent;
        SemanticProperties.SetDescription(this, Text);
    }
}
