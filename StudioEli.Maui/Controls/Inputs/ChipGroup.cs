// Depends on: Controls/Actions.cs (Chip), Controls/Layout/Stack.cs (Inline), Controls/Inputs/KeyInput.cs, Controls/Forms/IFormValueControl.cs
namespace StudioEli;

/// <summary>One chip in a ChipGroup: its label and an optional count. A string converts to one.</summary>
public sealed record ChipItem(string Text, int? Count = null)
{
    public static implicit operator ChipItem(string text) => new(text);
}

/// <summary>
/// ChipGroup is a wrapping row of chips with a selection model (K05, C-03). Single select behaves as a radio
/// group: arrows move the selection, Home and End jump. With IsMulti each chip toggles on its own.
/// </summary>
public class ChipGroup : ThemedView, IFormValueControl
{
    public static readonly BindableProperty ItemsProperty = Prop<ChipGroup, IList<ChipItem>?>(nameof(Items), null, structure: true);
    public static readonly BindableProperty SelectedIndexProperty = Prop<ChipGroup, int>(nameof(SelectedIndex), -1, BindingMode.TwoWay,
        changed: (g, _, n) =>
        {
            g.SelectionChanged?.Invoke(g, EventArgs.Empty);
            g.FormValueChanged?.Invoke(g, EventArgs.Empty);
        });
    public static readonly BindableProperty SelectedIndicesProperty = Prop<ChipGroup, IReadOnlyList<int>>(nameof(SelectedIndices), Array.Empty<int>(), BindingMode.TwoWay,
        changed: (g, _, n) =>
        {
            g.SelectionChanged?.Invoke(g, EventArgs.Empty);
            g.FormValueChanged?.Invoke(g, EventArgs.Empty);
        });
    public static readonly BindableProperty IsMultiProperty = Prop<ChipGroup, bool>(nameof(IsMulti), false);
    public static readonly BindableProperty KindProperty = Prop<ChipGroup, ChipKind>(nameof(Kind), ChipKind.Outline);
    public static readonly BindableProperty DensityProperty = Prop<ChipGroup, Density>(nameof(Density), Density.Comfortable);
    public static readonly BindableProperty LabelProperty = Prop<ChipGroup, string>(nameof(Label), "");

    public IList<ChipItem>? Items { get => (IList<ChipItem>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    /// <summary>The selected chip in single select, or -1.</summary>
    public int SelectedIndex { get => (int)GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    /// <summary>The selected chips in multi select, in item order.</summary>
    public IReadOnlyList<int> SelectedIndices { get => (IReadOnlyList<int>)GetValue(SelectedIndicesProperty); set => SetValue(SelectedIndicesProperty, value); }
    public bool IsMulti { get => (bool)GetValue(IsMultiProperty); set => SetValue(IsMultiProperty, value); }
    public ChipKind Kind { get => (ChipKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }
    /// <summary>The group name for assistive tech. Not shown.</summary>
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }

    public event EventHandler? SelectionChanged;
    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    readonly Inline _row = new(Tokens.Space.S8);
    readonly List<Chip> _chips = [];
    bool _invalid;

    public ChipGroup()
    {
        Content = _row;
        Ready();
    }

    object? IFormValueControl.FormValue
    {
        get => IsMulti
            ? SelectedIndices.Select(i => Items![i].Text).ToArray()
            : SelectedIndex >= 0 && Items is { } items && SelectedIndex < items.Count ? items[SelectedIndex].Text : null;
        set
        {
            var items = Items ?? [];
            if (IsMulti)
                SelectedIndices = value is IEnumerable<string> texts ? [.. texts.Select(t => IndexOf(items, t)).Where(i => i >= 0).Order()] : [];
            else
                SelectedIndex = value is string text ? IndexOf(items, text) : -1;
        }
    }

    static int IndexOf(IList<ChipItem> items, string text)
    {
        for (var i = 0; i < items.Count; i++)
            if (items[i].Text == text) return i;
        return -1;
    }

    /// <summary>The group shows no invalid border of its own; FormField draws the error line.</summary>
    public bool IsInvalid { get => _invalid; set => _invalid = value; }

    public bool FocusControl()
    {
        var target = IsMulti || SelectedIndex < 0 ? 0 : SelectedIndex;
        return target < _chips.Count && KeyInput.Focus(_chips[target]);
    }

    bool IsOn(int index) => IsMulti ? SelectedIndices.Contains(index) : SelectedIndex == index;

    void Press(int index)
    {
        if (IsMulti)
            SelectedIndices = IsOn(index) ? [.. SelectedIndices.Where(i => i != index)] : [.. SelectedIndices.Append(index).Order()];
        else
            SelectedIndex = index;
    }

    protected override void Rebuild()
    {
        _row.Clear();
        _chips.Clear();
        var items = Items ?? [];
        for (var i = 0; i < items.Count; i++)
        {
            var index = i;
            var chip = new Chip { Text = items[i].Text, Count = items[i].Count };
            chip.Clicked += (_, _) => Press(index);
            KeyInput.Attach(chip, k => OnKey(index, k), focused =>
            {
                chip.Ring.Update(focused);
                if (!focused) FormBlurred?.Invoke(this, EventArgs.Empty);
            });
            _chips.Add(chip);
            _row.Add(chip);
        }
    }

    bool OnKey(int index, KeyPress k)
    {
        if (k.Key is KeyName.Space or KeyName.Enter)
        {
            Press(index);
            return true;
        }
        if (IsMulti || _chips.Count == 0) return false;
        var rtl = (this as IView).FlowDirection == Microsoft.Maui.FlowDirection.RightToLeft;
        int? next = k.Key switch
        {
            KeyName.Right or KeyName.Down => (rtl && k.Key == KeyName.Right ? index - 1 : index + 1),
            KeyName.Left or KeyName.Up => (rtl && k.Key == KeyName.Left ? index + 1 : index - 1),
            KeyName.Home => 0,
            KeyName.End => _chips.Count - 1,
            _ => null,
        };
        if (next is not { } n) return false;
        n = (n + _chips.Count) % _chips.Count;
        SelectedIndex = n;
        KeyInput.Focus(_chips[n]);
        return true;
    }

    protected override void Restyle()
    {
        for (var i = 0; i < _chips.Count; i++)
        {
            var chip = _chips[i];
            chip.IsSelected = IsOn(i);
            chip.Kind = Kind;
            chip.Density = Density;
            chip.IsEnabled = IsEnabled;
            SemanticProperties.SetHint(chip, IsMulti ? (chip.IsSelected ? "Pressed" : "Not pressed") : chip.IsSelected ? "Selected" : "");
        }
        // No Description on the group: on iOS it would hide the chips from VoiceOver (maui/07). Each chip carries its state.
    }
}
