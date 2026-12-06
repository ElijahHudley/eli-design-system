// Depends on: Controls/Inputs/KeyInput.cs, Controls/Inputs/Symbol.cs
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace StudioEli;

/// <summary>
/// MessageScroller holds a thread (shared/04b, Conversation set). It stays pinned to the newest message while content
/// grows, stops following as soon as the person scrolls up, and then shows a NEW ▾ chip that returns to the end.
/// Set <see cref="Offset"/> before load to restore a saved position.
/// </summary>
public class MessageScroller : ThemedView
{
    public static readonly BindableProperty IsPinnedProperty = Prop<MessageScroller, bool>(nameof(IsPinned), true, BindingMode.TwoWay);
    public static readonly BindableProperty OffsetProperty = Prop<MessageScroller, double?>(nameof(Offset), null, BindingMode.TwoWay);
    public static readonly BindableProperty NewTextProperty = Prop<MessageScroller, string>(nameof(NewText), "New");
    public static readonly BindableProperty NewDescriptionProperty = Prop<MessageScroller, string>(nameof(NewDescription), "New messages");

    /// <summary>True while the view follows the newest content. Turns false when the person scrolls away from the end.</summary>
    public bool IsPinned { get => (bool)GetValue(IsPinnedProperty); set => SetValue(IsPinnedProperty, value); }
    /// <summary>
    /// The scroll position. Read it to save a thread's place; set it before the scroller loads to restore it (null
    /// starts at the end).
    /// </summary>
    public double? Offset { get => (double?)GetValue(OffsetProperty); set => SetValue(OffsetProperty, value); }
    /// <summary>The chip text, shown UPPERCASE with a down chevron.</summary>
    public string NewText { get => (string)GetValue(NewTextProperty); set => SetValue(NewTextProperty, value); }
    /// <summary>The chip's accessible name and the polite announcement when new content arrives off screen.</summary>
    public string NewDescription { get => (string)GetValue(NewDescriptionProperty); set => SetValue(NewDescriptionProperty, value); }

    /// <summary>The thread: Messages, MessageGroups and Markers, oldest first.</summary>
    public ObservableCollection<View> Items { get; } = [];

    /// <summary>Distance from the end that still counts as at the end.</summary>
    const double Slack = 24;

    readonly ScrollView _scroll = new() { Orientation = ScrollOrientation.Vertical };
    readonly VerticalStackLayout _stack = new() { Spacing = Tokens.Space.S16, Padding = new Thickness(0, Tokens.Space.S16) };
    readonly TextBlock _newText = new(Tokens.Text.Chip, Tokens.Key.AccentText);
    readonly Panel _chipFrame = new() { StrokeInk = Tokens.Key.AccentText };
    readonly Cell _chip;
    bool _programmatic, _pending, _hasNew, _restored;
    double _lastHeight;

    public MessageScroller()
    {
        _scroll.Content = _stack;
        var chevron = new Symbol(SymbolKind.ChevronDown, 8, Tokens.Key.AccentText) { VerticalOptions = LayoutOptions.Center };
        _chipFrame.Padding = new Thickness(Tokens.Space.S12, 0);
        _chipFrame.HeightRequest = Tokens.Dens.ChipCompact;
        _chipFrame.Content = new HorizontalStackLayout { Spacing = Tokens.Space.S6, Children = { _newText, chevron } };
        _newText.VerticalOptions = LayoutOptions.Center;
        var ring = new FocusRing();
        _chip = new Cell(new Grid { Children = { _chipFrame, ring } }, c => _chipFrame.FillInk = c.Hovered ? Tokens.Key.Surface : Tokens.Key.Bg)
        {
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.End,
            Margin = new Thickness(0, 0, 0, Tokens.Space.S12),
            IsVisible = false,
        };
        _chip.Interaction = c => c.Press(_chipFrame);
        _chip.Clicked += (_, _) => _ = ScrollToEndAsync(animated: !Motion.Reduced);
        KeyInput.AttachActivation(_chip, ring);

        Items.CollectionChanged += OnItems;
        _scroll.Scrolled += OnScrolled;
        _stack.SizeChanged += (_, _) => OnGrew();
        Loaded += (_, _) => Restore();
        Content = new Grid { Children = { _scroll, _chip } };
        Ready();
    }

    void OnItems(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add && e.NewStartingIndex == _stack.Count && e.NewItems is { } added)
        {
            foreach (View v in added) _stack.Add(v);
            return;
        }
        _stack.Clear();
        foreach (var v in Items) _stack.Add(v);
    }

    double MaxOffset => Math.Max(0, _scroll.ContentSize.Height - _scroll.Height);

    void OnScrolled(object? sender, ScrolledEventArgs e)
    {
        Offset = e.ScrollY;
        if (_programmatic) return;
        var atEnd = MaxOffset - e.ScrollY <= Slack;
        if (atEnd == IsPinned) return;
        IsPinned = atEnd;
        if (atEnd) SetNew(false);
    }

    void OnGrew()
    {
        var height = _stack.Height;
        var grew = height > _lastHeight + .5;
        _lastHeight = height;
        if (!grew || !_restored) return;
        if (IsPinned) Follow();
        else SetNew(true);
    }

    /// <summary>One scroll per dispatcher turn, however many size changes a streamed chunk causes.</summary>
    void Follow()
    {
        if (_pending) return;
        _pending = true;
        Dispatcher.Dispatch(async () =>
        {
            _pending = false;
            if (IsPinned) await ScrollToEndAsync(animated: false);
        });
    }

    void SetNew(bool on)
    {
        if (_hasNew == on) return;
        _hasNew = on;
        _chip.IsVisible = on;
        if (on) SemanticScreenReader.Default.Announce(NewDescription);
    }

    /// <summary>Returns to the newest message and pins again.</summary>
    public async Task ScrollToEndAsync(bool animated)
    {
        IsPinned = true;
        SetNew(false);
        _programmatic = true;
        try
        {
            await _scroll.ScrollToAsync(0, MaxOffset, animated);
        }
        finally
        {
            _programmatic = false;
        }
    }

    void Restore()
    {
        if (_restored) return;
        // Wait one turn so the first layout has a content size.
        Dispatcher.Dispatch(async () =>
        {
            _restored = true;
            _lastHeight = _stack.Height;
            if (Offset is { } saved && saved < MaxOffset - Slack)
            {
                IsPinned = false;
                _programmatic = true;
                try
                {
                    await _scroll.ScrollToAsync(0, saved, false);
                }
                finally
                {
                    _programmatic = false;
                }
            }
            else
            {
                await ScrollToEndAsync(animated: false);
            }
        });
    }

    protected override void Restyle()
    {
        _newText.Text = NewText;
        _newText.Type = Palette.IsExtremo ? Tokens.Text.ExLabel : Tokens.Text.Chip;
        SemanticProperties.SetDescription(_chip, NewDescription);
    }
}
