// Depends on: Controls/Kit.cs.
namespace StudioEli;

/// <summary>
/// Breadcrumb shows where a view sits (K34): tracked Mono steps joined by a slash. Earlier steps are ink-muted
/// links; the last is the current view in ink and is not pressable. Long trails drop middle steps behind an ellipsis.
/// </summary>
public class Breadcrumb : ThemedView
{
    public static readonly BindableProperty ItemsProperty = Prop<Breadcrumb, IList<string>?>(nameof(Items), null, structure: true);
    public static readonly BindableProperty MaxItemsProperty = Prop<Breadcrumb, int>(nameof(MaxItems), 4, structure: true);

    public IList<string>? Items { get => (IList<string>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    /// <summary>Above this the first step, an ellipsis and the last steps show.</summary>
    public int MaxItems { get => (int)GetValue(MaxItemsProperty); set => SetValue(MaxItemsProperty, value); }

    /// <summary>A step was pressed. The argument is its index in Items.</summary>
    public event EventHandler<int>? ItemClicked;

    readonly HorizontalStackLayout _row = new() { Spacing = Tokens.Space.S6 };

    public Breadcrumb()
    {
        Content = _row;
        HorizontalOptions = LayoutOptions.Start;
        Ready();
    }

    protected override void Rebuild()
    {
        _row.Clear();
        var items = Items ?? [];
        var shown = Enumerable.Range(0, items.Count).ToList();
        if (items.Count > Math.Max(2, MaxItems))
            shown = [0, -1, .. Enumerable.Range(items.Count - (Math.Max(2, MaxItems) - 1), Math.Max(2, MaxItems) - 1)];
        for (var n = 0; n < shown.Count; n++)
        {
            var i = shown[n];
            if (n > 0) _row.Add(DisplayParts.Decorative(new TextBlock(Tokens.Text.Label, Tokens.Key.InkFaint, "/") { VerticalOptions = LayoutOptions.Center }));
            if (i < 0)
            {
                _row.Add(new TextBlock(Tokens.Text.Label, Tokens.Key.InkFaint, "…") { VerticalOptions = LayoutOptions.Center });
                continue;
            }
            var last = i == items.Count - 1;
            var label = new TextBlock(Tokens.Text.Label, last ? Tokens.Key.Ink : Tokens.Key.InkMuted, items[i]) { VerticalOptions = LayoutOptions.Center };
            if (last)
            {
                SemanticProperties.SetDescription(label, $"{items[i]}, current");
                _row.Add(label);
                continue;
            }
            var index = i;
            var cell = new Cell(label, c => label.Ink = c.Hovered ? Tokens.Key.AccentText : Tokens.Key.InkMuted);
            cell.Interaction = c => c.Styler?.Invoke(c);
            cell.Clicked += (_, _) => ItemClicked?.Invoke(this, index);
            if (Platform.IsTouch) cell.MinimumHeightRequest = Tokens.Sizes.Touch;
            SemanticProperties.SetDescription(cell, items[i]);
            _row.Add(cell);
        }
    }

    protected override void Restyle() { }
}
