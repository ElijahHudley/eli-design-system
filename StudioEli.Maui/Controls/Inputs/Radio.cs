// Depends on: Controls/Inputs/KeyInput.cs, Controls/Forms/IFormValueControl.cs
namespace StudioEli;

/// <summary>
/// Radio is one exclusive option (K11, C-05; SYS-08): a square box, 14 on touch and 12 with a pointer, whose
/// selected state is an accent border around a 6 px accent square. Use inside a RadioGroup, which owns the
/// selection and the arrow keys.
/// </summary>
public class Radio : Pressable
{
    public static readonly BindableProperty LabelProperty = Prop<Radio, string>(nameof(Label), "");
    public static readonly BindableProperty IsSelectedProperty = Prop<Radio, bool>(nameof(IsSelected), false, BindingMode.TwoWay);
    public static readonly BindableProperty IsInvalidProperty = Prop<Radio, bool>(nameof(IsInvalid), false);

    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public bool IsSelected { get => (bool)GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }
    public bool IsInvalid { get => (bool)GetValue(IsInvalidProperty); set => SetValue(IsInvalidProperty, value); }

    readonly Panel _box = new() { VerticalOptions = LayoutOptions.Center };
    readonly Box _dot = new(Tokens.Key.Accent) { WidthRequest = 6, HeightRequest = 6, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _label = new(Tokens.Text.Body);
    internal readonly FocusRing Ring = new();
    /// <summary>Set by RadioGroup: "2 of 4".</summary>
    internal string? Position
    {
        get => _position;
        set
        {
            if (_position == value) return;
            _position = value;
            Refresh();
        }
    }
    string? _position;

    public Radio()
    {
        _box.Content = _dot;
        var boxCell = new Grid { VerticalOptions = LayoutOptions.Center, Children = { _box, Ring } };
        Content = new HorizontalStackLayout { Spacing = Tokens.Space.S10, Children = { boxCell, _label } };
        HorizontalOptions = LayoutOptions.Start;
        MinimumHeightRequest = Platform.IsTouch ? Tokens.Sizes.Touch : 24;
        KeyInput.AddPointerReset(this);
        Ready();
    }

    public Radio(string label) : this() => Label = label;

    protected override void OnClicked() => IsSelected = true;

    protected override void OnInteraction(bool pressChanged, bool hoverChanged)
    {
        if (pressChanged || Palette.IsExtremo) Feedback(_box, icon: true);
    }

    protected override void Restyle()
    {
        var p = Palette;
        var size = Platform.IsTouch ? 14 : 12;
        _box.WidthRequest = _box.HeightRequest = size;
        _dot.IsVisible = IsSelected;
        _dot.Ink = IsEnabled ? Tokens.Key.Accent : Tokens.Key.InkFaint;
        _box.FillInk = null;
        _box.StrokeInk = !IsEnabled ? Tokens.Key.Rule
            : IsInvalid ? Tokens.Trait.ErrorBorder(p)
            : IsSelected ? Tokens.Key.Accent
            : IsHovered ? Tokens.Key.Ink : Tokens.Key.Line;
        _label.Text = Label;
        _label.IsVisible = !string.IsNullOrEmpty(Label);
        _label.Type = p.IsExtremo ? Tokens.Text.ExBody : Tokens.Text.Body;
        _label.LineHeight = -1;
        _label.Ink = IsEnabled ? Tokens.Key.Ink : Tokens.Key.InkFaint;
        SemanticProperties.SetDescription(this, Label);
        var state = IsSelected ? "Selected" : "Not selected";
        SemanticProperties.SetHint(this, Position is null ? state : $"{state}, {Position}");
    }
}

/// <summary>
/// RadioGroup lays out Radios from Items, vertically by default, and keeps exactly one selected. One tab stop on
/// the selected option; arrows move and select, Home and End jump.
/// </summary>
public class RadioGroup : ThemedView, IFormValueControl
{
    public static readonly BindableProperty ItemsProperty = Prop<RadioGroup, IList<string>?>(nameof(Items), null, structure: true);
    public static readonly BindableProperty SelectedIndexProperty = Prop<RadioGroup, int>(nameof(SelectedIndex), -1, BindingMode.TwoWay,
        changed: (g, _, n) =>
        {
            g.SelectionChanged?.Invoke(g, n);
            g.FormValueChanged?.Invoke(g, EventArgs.Empty);
        });
    public static readonly BindableProperty IsHorizontalProperty = Prop<RadioGroup, bool>(nameof(IsHorizontal), false, structure: true);
    public static readonly BindableProperty IsInvalidProperty = Prop<RadioGroup, bool>(nameof(IsInvalid), false);

    public IList<string>? Items { get => (IList<string>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public int SelectedIndex { get => (int)GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    /// <summary>Options in a wrapping row instead of a column.</summary>
    public bool IsHorizontal { get => (bool)GetValue(IsHorizontalProperty); set => SetValue(IsHorizontalProperty, value); }
    public bool IsInvalid { get => (bool)GetValue(IsInvalidProperty); set => SetValue(IsInvalidProperty, value); }

    public event EventHandler<int>? SelectionChanged;
    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    readonly List<Radio> _radios = [];

    public RadioGroup() => Ready();

    object? IFormValueControl.FormValue
    {
        get => Items is { } items && SelectedIndex >= 0 && SelectedIndex < items.Count ? items[SelectedIndex] : null;
        set => SelectedIndex = value is string s && Items is { } items ? items.IndexOf(s) : -1;
    }

    public bool FocusControl() => _radios.Count > 0 && KeyInput.Focus(_radios[Math.Max(0, SelectedIndex)]);

    protected override void Rebuild()
    {
        _radios.Clear();
        Layout layout = IsHorizontal ? new Inline(Tokens.Space.S24) : new VerticalStackLayout { Spacing = Platform.IsTouch ? 0 : Tokens.Space.S8 };
        var items = Items ?? [];
        for (var i = 0; i < items.Count; i++)
        {
            var index = i;
            var radio = new Radio(items[i]);
            radio.Clicked += (_, _) => SelectedIndex = index;
            KeyInput.Attach(radio, k => OnKey(index, k), focused =>
            {
                radio.Ring.Update(focused);
                if (!focused) FormBlurred?.Invoke(this, EventArgs.Empty);
            });
            _radios.Add(radio);
            layout.Add(radio);
        }
        Content = layout;
    }

    bool OnKey(int index, KeyPress k)
    {
        if (_radios.Count == 0) return false;
        var rtl = (this as IView).FlowDirection == Microsoft.Maui.FlowDirection.RightToLeft;
        int? next = k.Key switch
        {
            KeyName.Space => index,
            KeyName.Down => index + 1,
            KeyName.Up => index - 1,
            KeyName.Right => index + (rtl ? -1 : 1),
            KeyName.Left => index + (rtl ? 1 : -1),
            KeyName.Home => 0,
            KeyName.End => _radios.Count - 1,
            _ => null,
        };
        if (next is not { } n) return false;
        n = (n + _radios.Count) % _radios.Count;
        SelectedIndex = n;
        KeyInput.Focus(_radios[n]);
        return true;
    }

    protected override void Restyle()
    {
        for (var i = 0; i < _radios.Count; i++)
        {
            var radio = _radios[i];
            radio.Position = $"{i + 1} of {_radios.Count}";
            radio.IsSelected = i == SelectedIndex;
            radio.IsInvalid = IsInvalid;
            radio.IsEnabled = IsEnabled;
        }
    }
}
