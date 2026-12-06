// Depends on: Controls/Inputs/KeyInput.cs, Controls/Inputs/Symbol.cs, Controls/Forms/IFormValueControl.cs
namespace StudioEli;

/// <summary>
/// Checkbox turns one option on or off within a set (K11, C-05). Square box, 18 on touch and 16 with a pointer;
/// checked is an accent fill with an on-accent check.
/// </summary>
public class Checkbox : Pressable, IFormValueControl
{
    public static readonly BindableProperty LabelProperty = Prop<Checkbox, string>(nameof(Label), "");
    public static readonly BindableProperty IsCheckedProperty = Prop<Checkbox, bool>(nameof(IsChecked), false, BindingMode.TwoWay,
        changed: (c, _, n) =>
        {
            c.CheckedChanged?.Invoke(c, new CheckedChangedEventArgs(n));
            c.FormValueChanged?.Invoke(c, EventArgs.Empty);
        });
    public static readonly BindableProperty IsIndeterminateProperty = Prop<Checkbox, bool>(nameof(IsIndeterminate), false, BindingMode.TwoWay);
    public static readonly BindableProperty IsInvalidProperty = Prop<Checkbox, bool>(nameof(IsInvalid), false);

    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public bool IsChecked { get => (bool)GetValue(IsCheckedProperty); set => SetValue(IsCheckedProperty, value); }
    /// <summary>Mixed state of a parent over a partly checked group. A press clears it and checks the box.</summary>
    public bool IsIndeterminate { get => (bool)GetValue(IsIndeterminateProperty); set => SetValue(IsIndeterminateProperty, value); }
    public bool IsInvalid { get => (bool)GetValue(IsInvalidProperty); set => SetValue(IsInvalidProperty, value); }

    public event EventHandler<CheckedChangedEventArgs>? CheckedChanged;
    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    readonly Panel _box = new() { VerticalOptions = LayoutOptions.Center };
    readonly Symbol _mark = new(SymbolKind.Check) { Weight = 2 };
    readonly TextBlock _label = new(Tokens.Text.Body);
    readonly FocusRing _ring = new();

    public Checkbox()
    {
        _box.Content = _mark;
        var boxCell = new Grid { VerticalOptions = LayoutOptions.Center, Children = { _box, _ring } };
        Content = new HorizontalStackLayout { Spacing = Tokens.Space.S10, Children = { boxCell, _label } };
        HorizontalOptions = LayoutOptions.Start;
        MinimumHeightRequest = Platform.IsTouch ? Tokens.Sizes.Touch : 24;
        KeyInput.Attach(this, k =>
        {
            if (k.Key != KeyName.Space) return false;
            Toggle();
            return true;
        }, focused =>
        {
            _ring.Update(focused);
            if (!focused) FormBlurred?.Invoke(this, EventArgs.Empty);
        });
        KeyInput.AddPointerReset(this);
        Ready();
    }

    object? IFormValueControl.FormValue { get => IsChecked; set => IsChecked = value is true; }

    public bool FocusControl() => KeyInput.Focus(this);

    protected override void OnClicked() => Toggle();

    void Toggle()
    {
        IsIndeterminate = false;
        IsChecked = !IsChecked;
    }

    protected override void OnInteraction(bool pressChanged, bool hoverChanged)
    {
        if (pressChanged || Palette.IsExtremo) Feedback(_box, icon: true);
    }

    protected override void Restyle()
    {
        var p = Palette;
        var size = Platform.IsTouch ? 18 : 16;
        var on = IsChecked || IsIndeterminate;
        _box.WidthRequest = _box.HeightRequest = size;
        _mark.Size = size - 4;
        _mark.Kind = IsIndeterminate ? SymbolKind.Dash : SymbolKind.Check;
        _mark.IsVisible = on;
        _mark.Ink = IsEnabled ? Tokens.Key.OnAccent : Tokens.Key.InkFaint;
        _box.FillInk = on && IsEnabled ? Tokens.Key.Accent : null;
        _box.StrokeInk = !IsEnabled ? Tokens.Key.Rule
            : IsInvalid ? Tokens.Trait.ErrorBorder(p)
            : on ? Tokens.Key.Accent
            : IsHovered ? Tokens.Key.Ink : Tokens.Key.Line;
        _label.Text = Label;
        _label.IsVisible = !string.IsNullOrEmpty(Label);
        _label.Type = p.IsExtremo ? Tokens.Text.ExBody : Tokens.Text.Body;
        _label.LineHeight = -1;
        _label.Ink = IsEnabled ? Tokens.Key.Ink : Tokens.Key.InkFaint;
        SemanticProperties.SetDescription(this, Label);
        SemanticProperties.SetHint(this, IsIndeterminate ? "Mixed" : IsChecked ? "Checked" : "Not checked");
    }
}
