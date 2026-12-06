// Depends on: Controls/Inputs/KeyInput.cs, Controls/Inputs/Symbol.cs, Controls/Forms/IFormValueControl.cs
using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;

namespace StudioEli;

/// <summary>An entry with no platform border, background or focus halo. Field draws the frame.</summary>
sealed class BareEntry : Entry
{
    static bool _configured;

    internal static void Configure()
    {
        if (_configured) return;
        _configured = true;
        Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("StudioEliBareEntry", (handler, view) =>
        {
            if (view is not BareEntry) return;
#if IOS || MACCATALYST
            handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
            handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
            handler.PlatformView.FocusEffect = null;
#elif ANDROID
            handler.PlatformView.Background = null;
            handler.PlatformView.SetPadding(0, 0, 0, 0);
#elif WINDOWS
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
            handler.PlatformView.Background = null;
            handler.PlatformView.Padding = new Microsoft.UI.Xaml.Thickness(0);
#endif
        });
    }
}

/// <summary>A multi-line editor with no platform border or background. Field draws the frame.</summary>
sealed class BareEditor : Editor
{
    static bool _configured;

    internal static void Configure()
    {
        if (_configured) return;
        _configured = true;
        Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("StudioEliBareEditor", (handler, view) =>
        {
            if (view is not BareEditor) return;
#if IOS || MACCATALYST
            handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
            handler.PlatformView.TextContainerInset = UIKit.UIEdgeInsets.Zero;
            handler.PlatformView.TextContainer.LineFragmentPadding = 0;
            handler.PlatformView.FocusEffect = null;
#elif ANDROID
            handler.PlatformView.Background = null;
            handler.PlatformView.SetPadding(0, 0, 0, 0);
#elif WINDOWS
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
            handler.PlatformView.Background = null;
            handler.PlatformView.Padding = new Microsoft.UI.Xaml.Thickness(0);
#endif
        });
    }
}

/// <summary>
/// Field is a labelled text input (K08, C-04): single line, password or multiline, with an optional leading
/// icon or prefix cell and an optional trailing action cell. The label is required.
/// </summary>
public class Field : ThemedView, IFormValueControl
{
    public static readonly BindableProperty LabelProperty = Prop<Field, string>(nameof(Label), "");
    public static readonly BindableProperty TextProperty = Prop<Field, string>(nameof(Text), "", BindingMode.TwoWay,
        changed: (f, _, n) => f.Sync(n));
    public static readonly BindableProperty PlaceholderProperty = Prop<Field, string>(nameof(Placeholder), "");
    public static readonly BindableProperty ErrorProperty = Prop<Field, string?>(nameof(Error), null);
    public static readonly BindableProperty KeyboardProperty = Prop<Field, Keyboard>(nameof(Keyboard), Keyboard.Default);
    public static readonly BindableProperty IsPasswordProperty = Prop<Field, bool>(nameof(IsPassword), false);
    public static readonly BindableProperty DensityProperty = Prop<Field, Density>(nameof(Density), Density.Comfortable);
    public static readonly BindableProperty IsMultilineProperty = Prop<Field, bool>(nameof(IsMultiline), false, structure: true);
    public static readonly BindableProperty CanRevealProperty = Prop<Field, bool>(nameof(CanReveal), false);
    public static readonly BindableProperty LeadingIconProperty = Prop<Field, IconKind?>(nameof(LeadingIcon), null);
    public static readonly BindableProperty LeadingTextProperty = Prop<Field, string?>(nameof(LeadingText), null);
    public static readonly BindableProperty TrailingActionTextProperty = Prop<Field, string?>(nameof(TrailingActionText), null);
    public static readonly BindableProperty TrailingActionCommandProperty = Prop<Field, ICommand?>(nameof(TrailingActionCommand), null);
    public static readonly BindableProperty LabelTrailingProperty = Prop<Field, string?>(nameof(LabelTrailing), null);
    public static readonly BindableProperty IsRequiredProperty = Prop<Field, bool>(nameof(IsRequired), false);
    public static readonly BindableProperty IsReadOnlyProperty = Prop<Field, bool>(nameof(IsReadOnly), false);
    public static readonly BindableProperty IsInvalidProperty = Prop<Field, bool>(nameof(IsInvalid), false);
    public static readonly BindableProperty MaxLengthProperty = Prop<Field, int>(nameof(MaxLength), int.MaxValue);
    public static readonly BindableProperty ShowCountProperty = Prop<Field, bool>(nameof(ShowCount), false);
    public static readonly BindableProperty ReturnTypeProperty = Prop<Field, ReturnType>(nameof(ReturnType), ReturnType.Default);

    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    /// <summary>Shown in ink-faint. It may not carry required information.</summary>
    public string Placeholder { get => (string)GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }
    /// <summary>The error message, or null when valid. Shown UPPERCASE under the field after "! ", so the state never rests on colour.</summary>
    public string? Error { get => (string?)GetValue(ErrorProperty); set => SetValue(ErrorProperty, value); }
    public Keyboard Keyboard { get => (Keyboard)GetValue(KeyboardProperty); set => SetValue(KeyboardProperty, value); }
    public bool IsPassword { get => (bool)GetValue(IsPasswordProperty); set => SetValue(IsPasswordProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }
    /// <summary>A multi-line editor that grows with its text. Enter adds a line; it never submits.</summary>
    public bool IsMultiline { get => (bool)GetValue(IsMultilineProperty); set => SetValue(IsMultilineProperty, value); }
    /// <summary>Adds the show / hide toggle to a password field.</summary>
    public bool CanReveal { get => (bool)GetValue(CanRevealProperty); set => SetValue(CanRevealProperty, value); }
    /// <summary>A 14 px icon before the text in ink-muted, such as Search.</summary>
    public IconKind? LeadingIcon { get => (IconKind?)GetValue(LeadingIconProperty); set => SetValue(LeadingIconProperty, value); }
    /// <summary>A prefix cell before the text with a rule after it, such as @ for a handle.</summary>
    public string? LeadingText { get => (string?)GetValue(LeadingTextProperty); set => SetValue(LeadingTextProperty, value); }
    /// <summary>The trailing action cell (82 wide, rule divider, accent-text label), such as RESOLVE.</summary>
    public string? TrailingActionText { get => (string?)GetValue(TrailingActionTextProperty); set => SetValue(TrailingActionTextProperty, value); }
    public ICommand? TrailingActionCommand { get => (ICommand?)GetValue(TrailingActionCommandProperty); set => SetValue(TrailingActionCommandProperty, value); }
    /// <summary>A data word at the end of the label row in accent-text, such as a strength score.</summary>
    public string? LabelTrailing { get => (string?)GetValue(LabelTrailingProperty); set => SetValue(LabelTrailingProperty, value); }
    /// <summary>Shows * in accent-text after the label; announced as required.</summary>
    public bool IsRequired { get => (bool)GetValue(IsRequiredProperty); set => SetValue(IsRequiredProperty, value); }
    public bool IsReadOnly { get => (bool)GetValue(IsReadOnlyProperty); set => SetValue(IsReadOnlyProperty, value); }
    /// <summary>Invalid border without a message line, for a FormField that draws the line itself.</summary>
    public bool IsInvalid { get => (bool)GetValue(IsInvalidProperty); set => SetValue(IsInvalidProperty, value); }
    public int MaxLength { get => (int)GetValue(MaxLengthProperty); set => SetValue(MaxLengthProperty, value); }
    /// <summary>Shows the "12 / 80" count under the field. Needs MaxLength.</summary>
    public bool ShowCount { get => (bool)GetValue(ShowCountProperty); set => SetValue(ShowCountProperty, value); }
    public ReturnType ReturnType { get => (ReturnType)GetValue(ReturnTypeProperty); set => SetValue(ReturnTypeProperty, value); }

    public event EventHandler? Completed;
    public event EventHandler? TrailingActionClicked;
    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    static readonly TextStyle MessageType = Tokens.Text.Label.Tracked(.14);

    readonly TextBlock _label = new(Tokens.Text.Label, Tokens.Key.InkMuted);
    readonly TextBlock _required = new(Tokens.Text.Label, Tokens.Key.AccentText, "*") { IsVisible = false };
    readonly TextBlock _labelTrailing = new(Tokens.Text.Label, Tokens.Key.AccentText) { HorizontalOptions = LayoutOptions.End };
    readonly Grid _labelRow = new() { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)] };
    readonly Panel _frame = new() { StrokeInk = Tokens.Key.Line };
    readonly Grid _inner = new() { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)] };
    readonly ContentView _inputSlot = new() { VerticalOptions = LayoutOptions.Fill };
    readonly Icon _leadingIcon = new() { Size = 14, Ink = Tokens.Key.InkMuted, Margin = new Thickness(0, 0, Tokens.Space.S10, 0) };
    readonly Grid _leadingCell = new() { WidthRequest = Tokens.Sizes.Touch };
    readonly TextBlock _leadingText = new(Tokens.Text.Body, Tokens.Key.AccentText) { HorizontalTextAlignment = TextAlignment.Center };
    readonly Cell _reveal;
    readonly Symbol _revealMark = new(SymbolKind.Eye, 14, Tokens.Key.InkMuted);
    readonly Cell _action;
    readonly TextBlock _actionLabel = new(Tokens.Text.ExButton, Tokens.Key.AccentText) { HorizontalTextAlignment = TextAlignment.Center };
    readonly TextBlock _message = new(MessageType, Tokens.Key.StatusErrorText);
    readonly TextBlock _count = new(Tokens.Text.Meta, Tokens.Key.InkMuted) { HorizontalOptions = LayoutOptions.End };
    readonly Grid _messageRow = new() { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = Tokens.Space.S12 };
    InputView _input;
    bool _revealed;

    static Field()
    {
        BareEntry.Configure();
        BareEditor.Configure();
    }

    public Field()
    {
        _labelRow.Add(new HorizontalStackLayout { Spacing = Tokens.Space.S4, Children = { _label, _required } }, 0);
        _labelRow.Add(_labelTrailing, 1);

        var leadingRule = Box.VRule();
        leadingRule.HorizontalOptions = LayoutOptions.End;
        _leadingCell.Add(_leadingText);
        _leadingCell.Add(leadingRule);
        _inner.Add(new HorizontalStackLayout { Children = { _leadingCell, _leadingIcon } }, 0);
        _inner.Add(_inputSlot, 1);

        _reveal = new Cell(_revealMark) { WidthRequest = Tokens.Sizes.Touch };
        _reveal.Clicked += (_, _) =>
        {
            _revealed = !_revealed;
            Refresh();
        };
        _inner.Add(_reveal, 2);

        var actionGrid = new Grid { WidthRequest = 82, Children = { _actionLabel } };
        var divider = Box.VRule();
        actionGrid.Add(divider);
        _action = new Cell(actionGrid);
        _action.Clicked += (_, _) =>
        {
            TrailingActionClicked?.Invoke(this, EventArgs.Empty);
            if (TrailingActionCommand?.CanExecute(Text) == true) TrailingActionCommand.Execute(Text);
        };
        _inner.Add(_action, 3);
        _frame.Content = _inner;

        _messageRow.Add(_message, 0);
        _messageRow.Add(_count, 1);
        _input = new BareEntry();
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { _labelRow, _frame, _messageRow } };
        Ready();
    }

    object? IFormValueControl.FormValue { get => Text; set => Text = value as string ?? value?.ToString() ?? ""; }

    public bool FocusControl() => _input.Focus();

    public new bool Focus() => _input.Focus();

    void Sync(string text)
    {
        if (_input.Text != text) _input.Text = text;
    }

    protected override void Rebuild()
    {
        var old = _input;
        old.TextChanged -= OnTextChanged;
        old.Focused -= OnFocus;
        old.Unfocused -= OnBlur;
        if (old is Entry oldEntry) oldEntry.Completed -= OnCompleted;

        _input = IsMultiline
            ? new BareEditor { AutoSize = EditorAutoSizeOption.TextChanges, FontFamily = Fonts.MonoRegular, FontSize = Tokens.Text.Body.Size }
            : new BareEntry { FontFamily = Fonts.MonoRegular, FontSize = Tokens.Text.Body.Size, VerticalTextAlignment = TextAlignment.Center };
        _input.VerticalOptions = LayoutOptions.Fill;
        _input.Text = Text;
        _input.TextChanged += OnTextChanged;
        _input.Focused += OnFocus;
        _input.Unfocused += OnBlur;
        if (_input is Entry entry) entry.Completed += OnCompleted;
        _inputSlot.Content = _input;
    }

    void OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        Text = e.NewTextValue ?? "";
        FormValueChanged?.Invoke(this, EventArgs.Empty);
    }

    void OnFocus(object? sender, FocusEventArgs e) => Refresh();

    void OnBlur(object? sender, FocusEventArgs e)
    {
        Refresh();
        FormBlurred?.Invoke(this, EventArgs.Empty);
    }

    void OnCompleted(object? sender, EventArgs e) => Completed?.Invoke(this, EventArgs.Empty);

    protected override void Restyle()
    {
        var p = Palette;
        var hasError = !string.IsNullOrEmpty(Error);
        var invalid = hasError || IsInvalid;
        var focused = _input.IsFocused;
        var compact = Density == Density.Compact;
        var control = compact ? Tokens.Dens.ControlCompact : p.IsExtremo ? Tokens.Sizes.Button : Tokens.Dens.ControlComfortable;

        _label.Text = Label;
        _label.Type = _required.Type = _labelTrailing.Type = Tokens.Trait.FieldLabel(p);
        _label.Ink = Tokens.Trait.FieldLabelInk(p);
        _label.IsVisible = !string.IsNullOrEmpty(Label);
        _required.IsVisible = IsRequired;
        _labelTrailing.Text = LabelTrailing;
        _labelRow.IsVisible = _label.IsVisible || !string.IsNullOrEmpty(LabelTrailing);
        ((VerticalStackLayout)Content).Spacing = p.IsExtremo ? Tokens.Space.S8 : Tokens.Space.S6;

        _input.Placeholder = Placeholder;
        _input.Keyboard = Keyboard;
        _input.MaxLength = MaxLength;
        _input.IsReadOnly = IsReadOnly;
        _input.IsEnabled = IsEnabled;
        _input.TextColor = p[IsEnabled ? Tokens.Key.Ink : Tokens.Key.InkFaint];
        _input.PlaceholderColor = p.InkFaint;
        _input.FontSize = p.IsExtremo ? Tokens.Text.ExBody.Size + 1 : Tokens.Text.Body.Size;
        if (_input is Entry entry)
        {
            entry.IsPassword = IsPassword && !_revealed;
            entry.ReturnType = ReturnType;
            entry.HeightRequest = control - 4;
        }
        else
        {
            _input.MinimumHeightRequest = Tokens.Space.S96;
            _input.Margin = new Thickness(0, Tokens.Space.S10);
        }

        // Focus doubles the border inward; the padding keeps the text from moving. An error keeps its colour on focus.
        var weight = focused && !IsReadOnly ? 2 : Tokens.Stroke.Hairline;
        _frame.StrokeThickness = weight;
        _frame.Padding = new Thickness(2 - weight);
        _frame.FillInk = p.IsExtremo && IsEnabled ? Tokens.Key.Surface : null;
        _frame.StrokeInk = !IsEnabled ? Tokens.Key.Rule : invalid ? Tokens.Trait.ErrorBorder(p) : focused ? Tokens.Key.AccentText : Tokens.Key.Line;

        var pad = p.IsExtremo ? 13 : Tokens.Space.S12;
        _leadingCell.IsVisible = !string.IsNullOrEmpty(LeadingText);
        _leadingText.Text = LeadingText;
        _leadingIcon.IsVisible = LeadingIcon is not null && !_leadingCell.IsVisible;
        if (LeadingIcon is { } icon) _leadingIcon.Kind = icon;
        _inputSlot.Margin = new Thickness(_leadingCell.IsVisible ? Tokens.Space.S12 : _leadingIcon.IsVisible ? 0 : pad, 0, Tokens.Space.S12, 0);
        _leadingIcon.Margin = new Thickness(pad, 0, Tokens.Space.S10, 0);

        _reveal.IsVisible = IsPassword && CanReveal && !IsMultiline;
        _revealMark.Kind = _revealed ? SymbolKind.EyeOff : SymbolKind.Eye;
        SemanticProperties.SetDescription(_reveal, _revealed ? "Hide password" : "Show password");

        _action.IsVisible = !string.IsNullOrEmpty(TrailingActionText);
        _actionLabel.Text = TrailingActionText;
        _actionLabel.Ink = IsEnabled ? Tokens.Key.AccentText : Tokens.Key.InkFaint;
        _action.IsEnabled = IsEnabled;
        if (_action.IsVisible) SemanticProperties.SetDescription(_action, TrailingActionText);

        _message.Text = hasError ? $"! {Error}" : "";
        _message.Type = p.IsExtremo ? Tokens.Text.ExMeta.Tracked(.12) : MessageType;
        _message.Ink = Tokens.Key.StatusErrorText;
        _count.IsVisible = ShowCount && MaxLength < int.MaxValue && !hasError;
        _count.Text = $"{Text.Length} / {MaxLength}";
        _messageRow.IsVisible = hasError || _count.IsVisible;

        // Android TalkBack breaks when Description sits on the entry itself (maui/07); the error goes to the container.
        SemanticProperties.SetDescription(this, IsRequired ? $"{Label}, required" : Label);
        SemanticProperties.SetHint(this, hasError ? Error : "");
    }
}

/// <summary>
/// Toggle switches one setting on or off at once. The label keeps the same wording on and off.
/// Geometry from the toggle trait tokens: 40 x 22 with a round knob, Extremo 34 x 19 with a square knob.
/// </summary>
public class Toggle : Pressable, IFormValueControl
{
    public static readonly BindableProperty LabelProperty = Prop<Toggle, string>(nameof(Label), "");
    public static readonly BindableProperty IsOnProperty = Prop<Toggle, bool>(nameof(IsOn), false, BindingMode.TwoWay,
        changed: (t, _, n) =>
        {
            t.Toggled?.Invoke(t, new ToggledEventArgs(n));
            t.FormValueChanged?.Invoke(t, EventArgs.Empty);
        });

    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public bool IsOn { get => (bool)GetValue(IsOnProperty); set => SetValue(IsOnProperty, value); }

    public event EventHandler<ToggledEventArgs>? Toggled;
    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    readonly Panel _track = new() { VerticalOptions = LayoutOptions.Center };
    // The knob is one of the few round shapes in the system (STUDIO ELI families); Extremo's is square.
    readonly Ellipse _knob = new() { HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Center };
    readonly Box _square = new() { HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _label = new(Tokens.Text.Label);
    readonly FocusRing _ring = new();

    public Toggle()
    {
        _track.Content = new Grid { Children = { _knob, _square } };
        var trackCell = new Grid { VerticalOptions = LayoutOptions.Center, Children = { _track, _ring } };
        Content = new HorizontalStackLayout { Spacing = Tokens.Space.S12, Children = { trackCell, _label } };
        HorizontalOptions = LayoutOptions.Start;
        MinimumHeightRequest = Tokens.Sizes.Touch;
        KeyInput.Attach(this, k =>
        {
            if (k.Key != KeyName.Space) return false;
            IsOn = !IsOn;
            return true;
        }, focused =>
        {
            _ring.Update(focused);
            if (!focused) FormBlurred?.Invoke(this, EventArgs.Empty);
        });
        KeyInput.AddPointerReset(this);
        Ready();
    }

    object? IFormValueControl.FormValue { get => IsOn; set => IsOn = value is true; }
    bool IFormValueControl.IsInvalid { get => false; set { } }
    public bool FocusControl() => KeyInput.Focus(this);

    protected override void OnClicked() => IsOn = !IsOn;

    protected override void Restyle()
    {
        var p = Palette;
        var ex = p.IsExtremo;
        var (w, h, knob, pad) = ex ? (34d, 19d, 15d, 2d) : (40d, 22d, 14d, 3d);
        var travel = w - knob - 2 * pad - (ex ? 2 : 0);
        _track.WidthRequest = w;
        _track.HeightRequest = h;
        _knob.WidthRequest = _knob.HeightRequest = _square.WidthRequest = _square.HeightRequest = ex ? knob - 2 : knob;
        _knob.Margin = _square.Margin = new Thickness(pad, 0, 0, 0);
        _knob.IsVisible = !ex;
        _square.IsVisible = ex;

        _label.Text = Label;
        _label.Ink = IsEnabled ? Tokens.Key.Ink : Tokens.Key.InkFaint;
        _label.IsVisible = !string.IsNullOrEmpty(Label);
        _track.StrokeInk = !IsEnabled ? Tokens.Key.Rule : IsOn && !ex ? Tokens.Key.Accent : Tokens.Key.Line;
        _track.FillInk = IsOn && IsEnabled && !ex ? Tokens.Key.Accent : null;
        _knob.Fill = new SolidColorBrush(!IsEnabled ? p.InkFaint : IsOn ? p.OnAccent : p.Ink);
        _square.Ink = !IsEnabled ? Tokens.Key.Rule : IsOn ? Tokens.Key.Accent : Tokens.Key.InkFaint;
        var target = ex ? _square : (View)_knob;
        Motion.Run(target, "se-knob", target.TranslationX, IsOn ? travel : 0, Tokens.Dur.D3, Tokens.Trait.EaseDefault(p), v => target.TranslationX = v);
        SemanticProperties.SetDescription(this, Label);
        SemanticProperties.SetHint(this, IsOn ? "On" : "Off");
    }
}

/// <summary>The axis-lock rule for a slider inside a scrolling panel (maui/06): after 10 pt of slop, horizontal ≥ 1.5 × vertical adjusts.</summary>
public enum AxisDecision
{
    Undecided,
    Adjust,
    Scroll,
}

/// <summary>Decides once per gesture whether a drag adjusts the slider or belongs to the scroll. Pure; no UI types.</summary>
public sealed class AxisLockArbiter
{
    public const double Slop = 10;
    public const double Ratio = 1.5;

    public AxisDecision Decision { get; private set; }

    public void Reset() => Decision = AxisDecision.Undecided;

    /// <summary>Feeds the total movement since the press. Once decided the answer never changes until Reset.</summary>
    public AxisDecision Feed(double dx, double dy)
    {
        if (Decision != AxisDecision.Undecided) return Decision;
        if (Math.Sqrt(dx * dx + dy * dy) < Slop) return Decision;
        Decision = Math.Abs(dx) >= Ratio * Math.Abs(dy) ? AxisDecision.Adjust : AxisDecision.Scroll;
        return Decision;
    }
}

/// <summary>Slider adjusts a numeric value in editors (K13, C-05): label, 2 px track, value.</summary>
public class Slider : ThemedView, IFormValueControl
{
    public static readonly BindableProperty LabelProperty = Prop<Slider, string>(nameof(Label), "");
    public static readonly BindableProperty ValueProperty = Prop<Slider, double>(nameof(Value), 0d, BindingMode.TwoWay,
        changed: (s, o, n) =>
        {
            s.ValueChanged?.Invoke(s, new ValueChangedEventArgs(o, n));
            s.FormValueChanged?.Invoke(s, EventArgs.Empty);
        });
    public static readonly BindableProperty MinimumProperty = Prop<Slider, double>(nameof(Minimum), 0d);
    public static readonly BindableProperty MaximumProperty = Prop<Slider, double>(nameof(Maximum), 1d);
    public static readonly BindableProperty DefaultValueProperty = Prop<Slider, double>(nameof(DefaultValue), 0d);
    public static readonly BindableProperty StepProperty = Prop<Slider, double>(nameof(Step), 0d);
    public static readonly BindableProperty FormatProperty = Prop<Slider, string>(nameof(Format), "+0.00;-0.00;0.00");
    public static readonly BindableProperty DensityProperty = Prop<Slider, Density>(nameof(Density), Density.Comfortable);
    public static readonly BindableProperty IsCentredProperty = Prop<Slider, bool>(nameof(IsCentred), false);
    public static readonly BindableProperty AxisLockProperty = Prop<Slider, bool>(nameof(AxisLock), Platform.IsTouch);

    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Minimum { get => (double)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    /// <summary>The value a double tap, double click or Delete returns to. The track is accent between it and Value.</summary>
    public double DefaultValue { get => (double)GetValue(DefaultValueProperty); set => SetValue(DefaultValueProperty, value); }
    /// <summary>Snap increment, or 0 for continuous.</summary>
    public double Step { get => (double)GetValue(StepProperty); set => SetValue(StepProperty, value); }
    /// <summary>Numeric format of the readout.</summary>
    public string Format { get => (string)GetValue(FormatProperty); set => SetValue(FormatProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }
    /// <summary>Marks the default value with a centre tick: bipolar adjustments such as temperature or tint.</summary>
    public bool IsCentred { get => (bool)GetValue(IsCentredProperty); set => SetValue(IsCentredProperty, value); }
    /// <summary>
    /// Touch inside a scrolling panel: a drag adjusts only when it is clearly horizontal, and moves the value
    /// relative to where it started. On by default on touch devices.
    /// </summary>
    public bool AxisLock { get => (bool)GetValue(AxisLockProperty); set => SetValue(AxisLockProperty, value); }

    /// <summary>True while a drag is in progress.</summary>
    public bool IsDragging => _dragging;

    public event EventHandler<ValueChangedEventArgs>? ValueChanged;
    /// <summary>A drag began. One drag is one undo step: snapshot here.</summary>
    public event EventHandler? DragStarted;
    public event EventHandler? DragCompleted;
    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    readonly TextBlock _label = new(Tokens.Text.Label.Tracked(.14), Tokens.Key.InkMuted);
    readonly TextBlock _value = new(Tokens.Text.Value.At(12)) { HorizontalTextAlignment = TextAlignment.End };
    readonly Canvas _track = new() { InputTransparent = false };
    readonly Grid _row;
    readonly FocusRing _ring = new();
    readonly AxisLockArbiter _arbiter = new();
    DateTime _lastDown;
    bool _dragging;
    PointF _start;
    double _startValue;

    public Slider()
    {
        _track.Paint = Paint;
        _track.StartInteraction += (_, e) => Down(e.Touches);
        _track.DragInteraction += (_, e) => Drag(e.Touches);
        _track.EndInteraction += (_, _) => Up();
        _track.CancelInteraction += (_, _) => Up();
        _row = new Grid
        {
            ColumnDefinitions = [new(92), new(GridLength.Star), new(64)],
            ColumnSpacing = Tokens.Space.S12,
        };
        _row.Add(_label, 0);
        _row.Add(_track, 1);
        _row.Add(_value, 2);
        Content = new Grid { Children = { _row, _ring } };
        KeyInput.Attach(this, OnKey, focused =>
        {
            _ring.Update(focused);
            if (!focused) FormBlurred?.Invoke(this, EventArgs.Empty);
        });
        KeyInput.AddPointerReset(_track);
        Ready();
    }

    object? IFormValueControl.FormValue { get => Value; set => Value = value is double d ? d : DefaultValue; }
    bool IFormValueControl.IsInvalid { get => false; set { } }
    public bool FocusControl() => KeyInput.Focus(this);

    double Range => Math.Max(double.Epsilon, Maximum - Minimum);
    bool Changed => Math.Abs(Value - DefaultValue) > Range * 1e-6;
    double Increment => Step > 0 ? Step : Range / 100;

    double Snap(double v)
    {
        if (Step > 0) v = Minimum + Math.Round((v - Minimum) / Step) * Step;
        return Math.Clamp(v, Minimum, Maximum);
    }

    /// <summary>Arrows ± step, Shift × 10, Alt ÷ 10, Home / End, Delete resets (SOURCE 15). Each key is one undo step.</summary>
    bool OnKey(KeyPress k)
    {
        var factor = k.Shift ? 10 : k.Alt ? .1 : 1;
        double? next = k.Key switch
        {
            KeyName.Right or KeyName.Up => Value + Increment * factor,
            KeyName.Left or KeyName.Down => Value - Increment * factor,
            KeyName.PageUp => Value + Increment * 10,
            KeyName.PageDown => Value - Increment * 10,
            KeyName.Home => Minimum,
            KeyName.End => Maximum,
            KeyName.Delete or KeyName.Backspace => DefaultValue,
            _ => null,
        };
        if (next is not { } v) return false;
        DragStarted?.Invoke(this, EventArgs.Empty);
        Value = Step > 0 && factor < 1 ? Math.Clamp(v, Minimum, Maximum) : Snap(v);
        DragCompleted?.Invoke(this, EventArgs.Empty);
        return true;
    }

    void Down(PointF[] touches)
    {
        if (!IsEnabled || touches.Length == 0) return;
        var now = DateTime.UtcNow;
        if ((now - _lastDown).TotalMilliseconds < 320)
        {
            // Double tap or double click: back to default over dur-3.
            _lastDown = default;
            DragStarted?.Invoke(this, EventArgs.Empty);
            Motion.Run(this, "se-reset", Value, DefaultValue, Tokens.Dur.D3, Tokens.Ease.Out, v => Value = v,
                finished: () => DragCompleted?.Invoke(this, EventArgs.Empty));
            return;
        }
        _lastDown = now;
        _dragging = true;
        _start = touches[0];
        _startValue = Value;
        _arbiter.Reset();
        this.AbortAnimation("se-reset");
        DragStarted?.Invoke(this, EventArgs.Empty);
        if (!AxisLock) Drag(touches);
    }

    void Drag(PointF[] touches)
    {
        if (!_dragging || touches.Length == 0 || _track.Width <= 0) return;
        var t = touches[0];
        if (AxisLock)
        {
            // Relative drag once the gesture is judged horizontal; a vertical start leaves the value alone.
            if (_arbiter.Feed(t.X - _start.X, t.Y - _start.Y) != AxisDecision.Adjust) return;
            Value = Snap(_startValue + (t.X - _start.X) / _track.Width * Range);
            return;
        }
        Value = Snap(Minimum + Math.Clamp(t.X / _track.Width, 0, 1) * Range);
    }

    void Up()
    {
        if (!_dragging) return;
        _dragging = false;
        DragCompleted?.Invoke(this, EventArgs.Empty);
    }

    void Paint(ICanvas canvas, RectF rect, Palette p)
    {
        var mid = rect.Center.Y;
        var weight = (float)Tokens.Stroke.Indicator;
        float X(double v) => rect.Left + (float)(Math.Clamp((v - Minimum) / Range, 0, 1) * rect.Width);

        canvas.FillColor = p.Rule;
        canvas.FillRectangle(rect.Left, mid - weight / 2, rect.Width, weight);
        var (a, b) = (X(DefaultValue), X(Value));
        canvas.FillColor = IsEnabled ? p.Accent : p.InkFaint;
        canvas.FillRectangle(Math.Min(a, b), mid - weight / 2, Math.Abs(b - a), weight);
        if (IsCentred)
        {
            canvas.FillColor = p.InkMuted;
            canvas.FillRectangle(a - .5f, mid - 4, (float)Tokens.Stroke.Hairline, 8);
        }
        canvas.FillColor = IsEnabled ? p.Ink : p.InkFaint;
        if (p.IsExtremo)
        {
            // Extremo knob: a 9 px ink square (C-05).
            var k = (float)Tokens.Trait.SliderKnobExtremo;
            canvas.FillRectangle(Math.Clamp(b - k / 2, rect.Left, rect.Right - k), mid - k / 2, k, k);
        }
        else
        {
            canvas.FillRectangle(Math.Clamp(b - .5f, rect.Left, rect.Right - 1), mid - 7, (float)Tokens.Stroke.Hairline, 14);
        }
    }

    protected override void Restyle()
    {
        _label.Text = Label;
        _value.Text = Value.ToString(Format, System.Globalization.CultureInfo.CurrentCulture);
        _value.Ink = !IsEnabled ? Tokens.Key.InkFaint : Changed ? Tokens.Key.AccentText : Tokens.Key.Ink;
        _row.HeightRequest = Density == Density.Compact ? Tokens.Dens.RowCompact : Tokens.Dens.RowComfortable;
        _track.Invalidate();
        SemanticProperties.SetDescription(this, Label);
        SemanticProperties.SetHint(this, _value.Text);
    }
}
