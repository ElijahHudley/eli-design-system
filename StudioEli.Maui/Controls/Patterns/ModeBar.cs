// Depends on: Controls/Patterns/NavItem.cs.
namespace StudioEli;

/// <summary>
/// ModeBar is the STUDIO ELI phone mode switch at the foot of the screen (P03, M40): equal cells with an icon over an
/// index code and tracked label (01 LIBRARY). The current mode shows its code in accent-text and its label and icon in
/// ink; the others are ink-faint. 56 tall over a hairline. Extremo phone apps use the existing TabBar instead.
/// </summary>
public class ModeBar : ThemedView
{
    public static readonly BindableProperty ItemsProperty = Prop<ModeBar, IList<NavItem>?>(nameof(Items), null, structure: true);
    public static readonly BindableProperty SelectedIndexProperty = Prop<ModeBar, int>(nameof(SelectedIndex), 0, BindingMode.TwoWay,
        changed: (m, _, n) => m.SelectionChanged?.Invoke(m, n));

    public IList<NavItem>? Items { get => (IList<NavItem>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public int SelectedIndex { get => (int)GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }

    public event EventHandler<int>? SelectionChanged;

    readonly Grid _cells = [];
    readonly List<(Icon? Icon, TextBlock Code, TextBlock Label, Cell Cell)> _parts = [];

    public ModeBar()
    {
        Content = new Grid { Children = { new Box(Tokens.Key.Bg), _cells, new Box(Tokens.Key.Rule) { HeightRequest = Tokens.Stroke.Hairline, VerticalOptions = LayoutOptions.Start } } };
        HeightRequest = Tokens.Measure.ModeBar;
        Ready();
    }

    protected override void Rebuild()
    {
        _cells.Clear();
        _parts.Clear();
        var items = Items ?? [];
        _cells.ColumnDefinitions = [.. items.Select(_ => new ColumnDefinition(GridLength.Star))];
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var icon = item.Icon is { } kind ? new Icon(kind, Tokens.Sizes.IconL, Tokens.Key.InkFaint) { HorizontalOptions = LayoutOptions.Center } : null;
            var code = new TextBlock(Tokens.Text.Label, Tokens.Key.InkFaint, item.Code);
            var label = new TextBlock(Tokens.Text.Label, Tokens.Key.InkFaint, item.Label);
            var line = new HorizontalStackLayout { Spacing = Tokens.Space.S6, HorizontalOptions = LayoutOptions.Center, Children = { code, label } };
            var stack = new VerticalStackLayout { Spacing = Tokens.Space.S4, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center };
            if (icon is not null) stack.Add(icon);
            stack.Add(line);
            var index = i;
            var cell = new Cell(stack);
            cell.Interaction = c => c.Press(stack);
            cell.Clicked += (_, _) => SelectedIndex = index;
            _cells.Add(cell, i);
            _parts.Add((icon, code, label, cell));
        }
    }

    protected override void Restyle()
    {
        var items = Items ?? [];
        for (var i = 0; i < _parts.Count; i++)
        {
            var (icon, code, label, cell) = _parts[i];
            var on = i == SelectedIndex;
            code.Ink = on ? Tokens.Key.AccentText : Tokens.Key.InkFaint;
            code.IsVisible = !string.IsNullOrEmpty(code.Text);
            label.Ink = on ? Tokens.Key.Ink : Tokens.Key.InkFaint;
            if (icon is not null) icon.Ink = on ? Tokens.Key.Ink : Tokens.Key.InkFaint;
            SemanticProperties.SetDescription(cell, items[i].Label);
            SemanticProperties.SetHint(cell, on ? $"Selected, mode {i + 1} of {items.Count}" : $"Mode {i + 1} of {items.Count}");
        }
    }
}
