// Depends on: Controls/Overlays/OverlayHost.cs, Controls/Inputs/KeyInput.cs
namespace StudioEli
{
    public enum DialogPresentation
    {
        /// <summary>Bottom sheet on touch below 720 wide, centred panel otherwise.</summary>
        Auto,
        /// <summary>Always the bottom sheet: square, bg, 1 px accent-text top edge.</summary>
        Sheet,
        /// <summary>Always the centred panel, 420 to 520 wide, 1 px accent-text frame.</summary>
        Panel,
    }

    /// <summary>
    /// Dialog asks for a decision or a short task on top of the page (K24, C-10). One API, two looks: a bottom
    /// sheet on narrow touch screens, a centred panel elsewhere. It opens in the window's OverlayHost with a scrim,
    /// hides the page behind it from assistive tech, closes on Esc and returns keyboard focus to its owner.
    /// <code>var result = await dialog.ShowAsync&lt;string&gt;(trigger, ct);</code>
    /// </summary>
    public class Dialog : ThemedView
    {
        public static readonly BindableProperty TitleProperty = Prop<Dialog, string?>(nameof(Title), null);
        public static readonly BindableProperty MetaProperty = Prop<Dialog, string?>(nameof(Meta), null);
        public static readonly BindableProperty ChildProperty = Prop<Dialog, View?>(nameof(Child), null, changed: (d, _, n) => d._slot.Content = n);
        public static readonly BindableProperty ActionsProperty = Prop<Dialog, IList<View>?>(nameof(Actions), null, structure: true);
        public static readonly BindableProperty PresentationProperty = Prop<Dialog, DialogPresentation>(nameof(Presentation), DialogPresentation.Auto);
        public static readonly BindableProperty IsDismissibleProperty = Prop<Dialog, bool>(nameof(IsDismissible), true);
        public static readonly BindableProperty IsOpenProperty = Prop<Dialog, bool>(nameof(IsOpen), false, BindingMode.TwoWay,
            changed: (d, _, n) => d.Toggle(n));

        /// <summary>Condensed UPPERCASE title.</summary>
        public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
        /// <summary>One count or data line under the title, such as 3 PHOTOS · 12.4 MB.</summary>
        public string? Meta { get => (string?)GetValue(MetaProperty); set => SetValue(MetaProperty, value); }
        /// <summary>The body: a form, a list, a picker. It scrolls when taller than the screen allows.</summary>
        public View? Child { get => (View?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }
        /// <summary>Action buttons, trailing-aligned on the panel and stacked full width on the sheet (primary first).</summary>
        public IList<View>? Actions { get => (IList<View>?)GetValue(ActionsProperty); set => SetValue(ActionsProperty, value); }
        public DialogPresentation Presentation { get => (DialogPresentation)GetValue(PresentationProperty); set => SetValue(PresentationProperty, value); }
        /// <summary>When true a press on the scrim, a drag down on the sheet and Esc close it with no result.</summary>
        public bool IsDismissible { get => (bool)GetValue(IsDismissibleProperty); set => SetValue(IsDismissibleProperty, value); }
        /// <summary>Opens and closes the dialog. ShowAsync is the awaited form.</summary>
        public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }

        /// <summary>The value the last Close passed, or null when dismissed.</summary>
        public object? Result { get; private set; }

        /// <summary>The element the dialog belongs to: picks the window and gets keyboard focus back on close.</summary>
        public Element? Owner { get; set; }

        public event EventHandler? Opened;
        public event EventHandler? Closed;

        readonly Box _scrim = new(Tokens.Key.Scrim) { Opacity = 0 };
        readonly Panel _panel = new() { StrokeThickness = 0 };
        readonly Box _topEdge = new(Tokens.Key.AccentText) { HeightRequest = Tokens.Stroke.Hairline, VerticalOptions = LayoutOptions.Start };
        readonly TextBlock _title = new(Tokens.Text.DisplayM);
        readonly TextBlock _meta = new(Tokens.Text.Label, Tokens.Key.InkMuted);
        readonly ContentView _slot = new();
        readonly ScrollView _scroll;
        readonly StackLayout _actions = new() { Spacing = Tokens.Space.S12 };
        readonly Grid _body = new() { RowDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], RowSpacing = Tokens.Space.S20 };
        OverlayHost? _host;
        TaskCompletionSource<object?>? _pending;
        CancellationTokenRegistration _registration;
        bool _sheet, _closing;

        public Dialog()
        {
            _title.Wrapping();
            _title.MaxLines = 2;
            SemanticProperties.SetHeadingLevel(_title, SemanticHeadingLevel.Level1);
            _scroll = new ScrollView { Content = FlushBody ? null : _slot };
            _body.Add(new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { _title, _meta } }, 0, 0);
            _body.Add(FlushBody ? _slot : _scroll, 0, 1);
            _body.Add(_actions, 0, 2);
            _panel.Content = new Grid { Children = { _body, _topEdge } };

            var close = new TapGestureRecognizer();
            close.Tapped += (_, _) =>
            {
                KeyInput.PointerUsed();
                if (IsDismissible) Close();
            };
            _scrim.GestureRecognizers.Add(close);

            var drag = new PanGestureRecognizer();
            drag.PanUpdated += OnDrag;
            _panel.GestureRecognizers.Add(drag);

            Content = new Grid { Children = { _scrim, _panel } };
            KeyInput.Attach(this, OnKey);
            SizeChanged += (_, _) => Refresh();
            Ready();
        }

        /// <summary>Opens the dialog and completes with the value passed to Close, or null when dismissed or cancelled.</summary>
        public Task<object?> ShowAsync(Element? owner = null, CancellationToken cancellationToken = default)
        {
            if (cancellationToken.IsCancellationRequested) return Task.FromResult<object?>(null);
            _pending?.TrySetResult(null);
            _pending = new TaskCompletionSource<object?>();
            var pending = _pending;
            Owner = owner ?? Owner;
            _registration.Dispose();
            _registration = cancellationToken.Register(() => Dispatcher.Dispatch(() => Close()));
            IsOpen = true;
            if (!IsOpen) pending.TrySetResult(null);
            return pending.Task;
        }

        /// <summary>Opens the dialog and completes with the result as <typeparamref name="TResult"/>, or default.</summary>
        public async Task<TResult?> ShowAsync<TResult>(Element? owner = null, CancellationToken cancellationToken = default)
        {
            var result = await ShowAsync(owner, cancellationToken);
            return result is TResult value ? value : default;
        }

        /// <summary>Closes the dialog with <paramref name="result"/>.</summary>
        public void Close(object? result = null)
        {
            if (!IsOpen) return;
            Result = result;
            IsOpen = false;
        }

        /// <summary>The view that takes keyboard focus on open: the first action, or the dialog itself.</summary>
        protected virtual View? InitialFocus() => Actions?.FirstOrDefault(a => a.IsEnabled);

        /// <summary>Keys while the dialog has keyboard focus. Esc closes a dismissible dialog.</summary>
        protected virtual bool OnKey(KeyPress key)
        {
            if (key.Key != KeyName.Escape || !IsDismissible) return false;
            Close();
            return true;
        }

        /// <summary>Width of the centred panel for a host of <paramref name="hostWidth"/>: 40 %, clamped to 420–520.</summary>
        protected virtual double PanelWidth(double hostWidth) => Math.Min(Math.Clamp(hostWidth * .4, 420, 520), hostWidth - 2 * Tokens.Space.S16);

        /// <summary>True for a sheet that fills the height of the screen, such as the command palette on a phone.</summary>
        protected virtual bool FillsSheet => false;

        /// <summary>
        /// True when the child lays itself out edge to edge and scrolls its own content: no body padding and no
        /// outer scroll. Read once, in the constructor; overrides must return a constant.
        /// </summary>
        protected virtual bool FlushBody => false;

        /// <summary>True while the dialog uses the bottom-sheet look.</summary>
        protected bool IsSheet => _sheet;

        void Toggle(bool open)
        {
            if (open)
            {
                if (_host is null)
                {
                    _host = OverlayHost.For(Owner);
                    if (_host is null)
                    {
                        IsOpen = false;
                        return;
                    }
                    _host.ShowModal(this);
                }
                // Reopened while closing: the close animation is aborted and the dialog stays in the host.
                Result = null;
                _closing = false;
                Refresh();
                Animate(true);
            }
            else if (_host is not null && !_closing)
            {
                _closing = true;
                Animate(false);
            }
        }

        void Animate(bool open)
        {
            var reduced = Motion.Reduced;
            var fade = !_sheet || reduced;
            var extremo = Palette.IsExtremo;
            var travel = Math.Max(_panel.Height > 0 ? _panel.Height : Height, 200);
            if (open)
            {
                _panel.Opacity = fade ? 0 : 1;
                _panel.TranslationY = fade ? 0 : Math.Max(travel, _host?.Height ?? 400);
                Motion.Run(_scrim, "se-scrim", 0, 1, reduced ? 200 : 350, Tokens.Ease.In, v => _scrim.Opacity = v, extremo, keepUnderReducedMotion: true);
                var from = _panel.TranslationY;
                Motion.Run(this, "se-dialog", 0, 1, reduced ? 200 : _sheet ? Tokens.Dur.SheetOpen : Tokens.Dur.D3, Tokens.Ease.Standard, v =>
                {
                    if (fade) _panel.Opacity = v;
                    else _panel.TranslationY = (1 - v) * from;
                }, extremo, keepUnderReducedMotion: true, finished: () =>
                {
                    Dispatcher.Dispatch(() =>
                    {
                        if (!KeyInput.Focus(InitialFocus() ?? this)) KeyInput.Focus(this);
                        if (!string.IsNullOrEmpty(Title)) _title.SetSemanticFocus();
                    });
                    Opened?.Invoke(this, EventArgs.Empty);
                });
            }
            else
            {
                var from = _panel.TranslationY;
                Motion.Run(_scrim, "se-scrim", _scrim.Opacity, 0, reduced ? 200 : Tokens.Dur.SheetClose, Easing.Linear, v => _scrim.Opacity = v, extremo, keepUnderReducedMotion: true);
                Motion.Run(this, "se-dialog", 0, 1, reduced ? 200 : Tokens.Dur.SheetClose, Tokens.Ease.Standard, v =>
                {
                    if (fade) _panel.Opacity = 1 - v;
                    else _panel.TranslationY = from + (travel - from) * v;
                }, extremo, keepUnderReducedMotion: true, finished: Finish);
            }
        }

        void Finish()
        {
            _host?.CloseModal(this);
            _host = null;
            _closing = false;
            _registration.Dispose();
            if (Owner is View owner && KeyInput.LastInputWasKeyboard) KeyInput.Focus(owner);
            Closed?.Invoke(this, EventArgs.Empty);
            var pending = _pending;
            _pending = null;
            pending?.TrySetResult(Result);
        }

        void OnDrag(object? sender, PanUpdatedEventArgs e)
        {
            if (!_sheet || !IsDismissible || !IsOpen || _closing) return;
            switch (e.StatusType)
            {
                case GestureStatus.Running:
                    _panel.TranslationY = Math.Max(0, e.TotalY);
                    break;
                case GestureStatus.Completed or GestureStatus.Canceled:
                    if (_panel.TranslationY > Math.Min(96, _panel.Height / 3)) Close();
                    else Motion.Run(_panel, "se-sheet", _panel.TranslationY, 0, Tokens.Dur.D3, Tokens.Ease.Standard, v => _panel.TranslationY = v);
                    break;
            }
        }

        protected override void Rebuild()
        {
            _actions.Clear();
            foreach (var action in Actions ?? []) _actions.Add(action);
        }

        protected override void Restyle()
        {
            var p = Palette;
            var width = Width > 0 ? Width : _host?.Width ?? 0;
            var height = Height > 0 ? Height : _host?.Height ?? 0;
            _sheet = Presentation == DialogPresentation.Sheet || (Presentation == DialogPresentation.Auto && Platform.IsTouch && width < Tokens.Bp.Compact);

            _title.Text = Title;
            _title.Type = p.IsExtremo ? Tokens.Text.ExTitle.At(24) : Tokens.Text.DisplayM;
            _title.IsVisible = !string.IsNullOrEmpty(Title);
            _meta.Text = Meta;
            _meta.Type = p.IsExtremo ? Tokens.Text.ExLabel : Tokens.Text.Label;
            _meta.IsVisible = !string.IsNullOrEmpty(Meta);
            ((View)_body.Children[0]).IsVisible = _title.IsVisible || _meta.IsVisible;
            _actions.IsVisible = _actions.Count > 0;

            _panel.FillInk = Tokens.Key.Bg;
            _panel.StrokeInk = Tokens.Key.AccentText;
            _panel.StrokeThickness = _sheet ? 0 : Tokens.Stroke.Hairline;
            if (!_sheet && Tokens.Shadows.Dialog(p) is { } shadow) _panel.Shadow = shadow;
            else _panel.ClearValue(ShadowProperty);
            _topEdge.IsVisible = _sheet;
            _panel.VerticalOptions = _sheet ? FillsSheet ? LayoutOptions.Fill : LayoutOptions.End : LayoutOptions.Center;
            _panel.HorizontalOptions = _sheet ? LayoutOptions.Fill : LayoutOptions.Center;
            _panel.WidthRequest = _sheet || width <= 0 ? -1 : PanelWidth(width);
            _panel.MaximumHeightRequest = height > 0 ? (_sheet ? height - Tokens.Space.S24 : height * .9) : double.PositiveInfinity;
            _panel.Margin = _sheet && FillsSheet ? new Thickness(0, Tokens.Space.S24, 0, 0) : 0;
            _body.Padding = FlushBody ? 0 : _sheet ? new Thickness(Tokens.Space.S16, Tokens.Space.S20, Tokens.Space.S16, Tokens.Space.S24) : new Thickness(Tokens.Space.S24);
            _body.RowSpacing = FlushBody ? 0 : Tokens.Space.S20;

            _actions.Orientation = _sheet ? StackOrientation.Vertical : StackOrientation.Horizontal;
            _actions.HorizontalOptions = _sheet ? LayoutOptions.Fill : LayoutOptions.End;
            foreach (var view in _actions.Children.OfType<View>()) view.HorizontalOptions = _sheet ? LayoutOptions.Fill : LayoutOptions.Start;
        }
    }
}

namespace StudioEli.Overlays
{
    /// <summary>
    /// The overlay Panel of K24: a Dialog always presented as the centred panel, whatever the screen.
    /// It lives in StudioEli.Overlays because StudioEli.Panel is the hairline frame primitive; import this
    /// namespace with an alias (<c>using OverlayPanel = StudioEli.Overlays.Panel;</c>) next to StudioEli.
    /// </summary>
    public class Panel : Dialog
    {
        public Panel() => Presentation = DialogPresentation.Panel;
    }
}
