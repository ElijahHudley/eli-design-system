// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>One label and its value. Tone is a status or accent token for the value, or null for ink.</summary>
public sealed record KeyValue(string Label, string Value, string? Tone = null);

/// <summary>
/// KeyValueList lists facts (K24): a tracked faint label on the left, the value on the right, a hairline under
/// each row. Each row reads as "label, value".
/// </summary>
public class KeyValueList : ThemedView
{
    public static readonly BindableProperty ItemsProperty = Prop<KeyValueList, IList<KeyValue>?>(nameof(Items), null, structure: true);
    public static readonly BindableProperty IsStackedProperty = Prop<KeyValueList, bool>(nameof(IsStacked), false, structure: true);

    public IList<KeyValue>? Items { get => (IList<KeyValue>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    /// <summary>Label over value instead of side by side: narrow panels.</summary>
    public bool IsStacked { get => (bool)GetValue(IsStackedProperty); set => SetValue(IsStackedProperty, value); }

    readonly VerticalStackLayout _stack = [];
    readonly List<(TextBlock Label, TextBlock Value, KeyValue Item)> _rows = [];

    public KeyValueList()
    {
        Content = _stack;
        Ready();
    }

    protected override void Rebuild()
    {
        _stack.Clear();
        _rows.Clear();
        foreach (var item in Items ?? [])
        {
            var label = new TextBlock(Tokens.Text.ExLabel.Tracked(.2), Tokens.Key.InkFaint, item.Label) { VerticalOptions = LayoutOptions.Center };
            var value = new TextBlock(Tokens.Text.Value, null, item.Value)
            {
                HorizontalTextAlignment = IsStacked ? TextAlignment.Start : TextAlignment.End,
                VerticalOptions = LayoutOptions.Center,
            }.Wrapping();
            var grid = new Grid { Padding = new Thickness(0, Tokens.Space.S12, 0, Tokens.Space.S12) };
            if (IsStacked)
            {
                grid.RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)];
                grid.RowSpacing = Tokens.Space.S4;
                grid.Add(label, 0, 0);
                grid.Add(value, 0, 1);
            }
            else
            {
                grid.ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)];
                grid.ColumnSpacing = Tokens.Space.S16;
                grid.Add(label, 0);
                grid.Add(value, 1);
            }
            var row = new Grid { Children = { grid, Box.HRule(Tokens.Key.RuleFaint) } };
            AutomationProperties.SetIsInAccessibleTree(row, true);
            SemanticProperties.SetDescription(row, $"{item.Label}, {item.Value}");
            _stack.Add(row);
            _rows.Add((label, value, item));
        }
    }

    protected override void Restyle()
    {
        var p = Palette;
        foreach (var (label, value, item) in _rows)
        {
            label.Type = p.IsExtremo ? Tokens.Text.ExLabel.Tracked(.2) : Tokens.Text.Meta;
            value.Ink = item.Tone ?? Tokens.Key.Ink;
        }
    }
}
