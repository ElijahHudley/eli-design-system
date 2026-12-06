// Depends on: Controls/Forms.cs (BareEntry), Controls/Inputs/VisibilityGate.cs, Controls/Forms/IFormValueControl.cs
namespace StudioEli;

/// <summary>
/// InputOTP takes a one-time code (C-04): Length square cells in Mono, one character each, with the current cell
/// in accent-text and a blinking caret while focused. One hidden entry takes the typing, so paste and the
/// platform's code autofill fill every cell at once. Completed fires when the last cell fills.
/// </summary>
public class InputOTP : ThemedView, IFormValueControl
{
    public static readonly BindableProperty LengthProperty = Prop<InputOTP, int>(nameof(Length), 6, structure: true);
    public static readonly BindableProperty CodeProperty = Prop<InputOTP, string>(nameof(Code), "", BindingMode.TwoWay,
        changed: (o, _, n) =>
        {
            if (o._entry.Text != n) o._entry.Text = n;
            o.FormValueChanged?.Invoke(o, EventArgs.Empty);
            if (n.Length == o.Length) o.Completed?.Invoke(o, n);
        });
    public static readonly BindableProperty IsNumericProperty = Prop<InputOTP, bool>(nameof(IsNumeric), true);
    public static readonly BindableProperty GroupSizeProperty = Prop<InputOTP, int>(nameof(GroupSize), 3, structure: true);
    public static readonly BindableProperty IsInvalidProperty = Prop<InputOTP, bool>(nameof(IsInvalid), false);
    public static readonly BindableProperty LabelProperty = Prop<InputOTP, string>(nameof(Label), "Code");

    /// <summary>Number of cells, 4 to 8.</summary>
    public int Length { get => (int)GetValue(LengthProperty); set => SetValue(LengthProperty, value); }
    public string Code { get => (string)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    /// <summary>Digits only, with the numeric keyboard. False allows letters and digits, uppercased.</summary>
    public bool IsNumeric { get => (bool)GetValue(IsNumericProperty); set => SetValue(IsNumericProperty, value); }
    /// <summary>Cells per group; a dash separates groups. 0 for one group.</summary>
    public int GroupSize { get => (int)GetValue(GroupSizeProperty); set => SetValue(GroupSizeProperty, value); }
    public bool IsInvalid { get => (bool)GetValue(IsInvalidProperty); set => SetValue(IsInvalidProperty, value); }
    /// <summary>The spoken name.</summary>
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }

    public event EventHandler<string>? Completed;
    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    readonly HorizontalStackLayout _row = new() { Spacing = Tokens.Space.S8 };
    readonly List<(Panel Frame, TextBlock Char, Box Caret)> _cells = [];
    readonly BareEntry _entry = new() { Opacity = .011, FontFamily = Fonts.MonoRegular };
    readonly VisibilityGate _gate;
    bool _caretOn;

    static InputOTP() => BareEntry.Configure();

    public InputOTP()
    {
        _entry.TextChanged += (_, e) =>
        {
            var clean = Clean(e.NewTextValue);
            if (clean != e.NewTextValue) _entry.Text = clean;
            Code = clean;
        };
        _entry.Focused += (_, _) => Refresh();
        _entry.Unfocused += (_, _) =>
        {
            Refresh();
            FormBlurred?.Invoke(this, EventArgs.Empty);
        };
        // The entry sits over the cells, nearly transparent, so a tap anywhere focuses it and selection gestures reach it.
        Content = new Grid { HorizontalOptions = LayoutOptions.Start, Children = { _row, _entry } };
        _gate = new VisibilityGate(this, _ => Refresh());
        Ready();
    }

    object? IFormValueControl.FormValue { get => Code; set => Code = Clean(value as string); }

    public bool FocusControl() => _entry.Focus();

    string Clean(string? text)
    {
        var n = Math.Clamp(Length, 4, 8);
        var chars = (text ?? "").Where(c => IsNumeric ? char.IsAsciiDigit(c) : char.IsAsciiLetterOrDigit(c)).Take(n);
        var s = string.Concat(chars);
        return IsNumeric ? s : s.ToUpperInvariant();
    }

    protected override void Rebuild()
    {
        _row.Clear();
        _cells.Clear();
        var n = Math.Clamp(Length, 4, 8);
        for (var i = 0; i < n; i++)
        {
            if (GroupSize > 0 && i > 0 && i % GroupSize == 0)
                _row.Add(new Box(Tokens.Key.InkFaint) { WidthRequest = Tokens.Space.S8, HeightRequest = Tokens.Stroke.Hairline + 1, VerticalOptions = LayoutOptions.Center });
            var ch = new TextBlock(Tokens.Text.Value, Tokens.Key.Ink) { HorizontalTextAlignment = TextAlignment.Center, VerticalOptions = LayoutOptions.Center };
            var caret = new Box(Tokens.Key.AccentText) { WidthRequest = Tokens.Stroke.Indicator, HeightRequest = 18, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, IsVisible = false };
            var frame = new Panel { Content = new Grid { Children = { ch, caret } }, InputTransparent = true };
            _cells.Add((frame, ch, caret));
            _row.Add(frame);
        }
        _entry.MaxLength = n;
        AutomationProperties.SetIsInAccessibleTree(_row, false);
    }

    protected override void Restyle()
    {
        var p = Palette;
        var side = Platform.IsTouch ? 48 : 44;
        var focused = _entry.IsFocused;
        var code = Code ?? "";
        var current = Math.Min(code.Length, _cells.Count - 1);
        for (var i = 0; i < _cells.Count; i++)
        {
            var (frame, ch, caret) = _cells[i];
            frame.WidthRequest = frame.HeightRequest = side;
            var active = focused && i == current;
            frame.StrokeThickness = active ? 2 : Tokens.Stroke.Hairline;
            frame.FillInk = p.IsExtremo && IsEnabled ? Tokens.Key.Surface : null;
            frame.StrokeInk = !IsEnabled ? Tokens.Key.Rule : IsInvalid ? Tokens.Trait.ErrorBorder(p) : active ? Tokens.Key.AccentText : i < code.Length ? Tokens.Key.Ink : Tokens.Key.Line;
            ch.Text = i < code.Length ? code[i].ToString() : "";
            ch.Type = p.IsExtremo ? Tokens.Text.ExBody.At(18) : Tokens.Text.Value.At(18);
            ch.Ink = IsEnabled ? Tokens.Key.Ink : Tokens.Key.InkFaint;
            caret.IsVisible = active && i >= code.Length;
        }
        _entry.Keyboard = IsNumeric ? Keyboard.Numeric : Keyboard.Plain;
        _entry.IsEnabled = IsEnabled;
        _entry.TextColor = Colors.Transparent;
        SemanticProperties.SetDescription(_entry, Label);
        SemanticProperties.SetHint(_entry, $"{code.Length} of {_cells.Count}");

        var blink = focused && _gate.IsOpen && code.Length < _cells.Count && !Motion.Reduced;
        if (blink && !_caretOn)
        {
            _caretOn = true;
            // Steps on and off every 530 ms, the platform caret rate.
            new Animation(v => SetCaretOpacity(v < .5 ? 1 : 0), 0, 1).Commit(this, "se-caret", 16, 1060, Easing.Linear, repeat: () => _caretOn);
        }
        else if (!blink && _caretOn)
        {
            _caretOn = false;
            this.AbortAnimation("se-caret");
            SetCaretOpacity(1);
        }
    }

    void SetCaretOpacity(double o)
    {
        foreach (var (_, _, caret) in _cells) caret.Opacity = o;
    }
}
