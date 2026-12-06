// Depends on: Controls/Kit.cs.
namespace StudioEli;

/// <summary>
/// KeywordChips edits the keywords on a frame (T25, D01): square outline chips that wrap, each with its word and a
/// remove square, and a trailing dashed + chip that raises AddClicked (the consumer opens its own field). Removing a
/// keyword is announced.
/// </summary>
public class KeywordChips : ThemedView
{
    public static readonly BindableProperty KeywordsProperty = Prop<KeywordChips, IList<string>?>(nameof(Keywords), null, structure: true);
    public static readonly BindableProperty IsEditableProperty = Prop<KeywordChips, bool>(nameof(IsEditable), true, structure: true);
    public static readonly BindableProperty AddTextProperty = Prop<KeywordChips, string>(nameof(AddText), "Keyword", structure: true);

    /// <summary>The keywords. A mutable list is edited in place when one is removed.</summary>
    public IList<string>? Keywords { get => (IList<string>?)GetValue(KeywordsProperty); set => SetValue(KeywordsProperty, value); }
    public bool IsEditable { get => (bool)GetValue(IsEditableProperty); set => SetValue(IsEditableProperty, value); }
    public string AddText { get => (string)GetValue(AddTextProperty); set => SetValue(AddTextProperty, value); }

    public event EventHandler<string>? KeywordRemoved;
    public event EventHandler? AddClicked;

    readonly FlexLayout _flex = new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Center };

    public KeywordChips()
    {
        Content = _flex;
        Ready();
    }

    /// <summary>Adds a keyword and redraws. Duplicates are ignored, case-insensitively.</summary>
    public void Add(string keyword)
    {
        keyword = keyword.Trim();
        if (keyword.Length == 0) return;
        var list = Keywords?.ToList() ?? [];
        if (list.Any(k => string.Equals(k, keyword, StringComparison.OrdinalIgnoreCase))) return;
        list.Add(keyword);
        Keywords = list;
    }

    protected override void Rebuild()
    {
        _flex.Clear();
        foreach (var keyword in Keywords ?? []) _flex.Add(Chip(keyword));
        if (IsEditable) _flex.Add(AddChip());
    }

    View Chip(string keyword)
    {
        var label = new TextBlock(Tokens.Text.Chip, Tokens.Key.Ink, keyword) { VerticalOptions = LayoutOptions.Center };
        var row = new HorizontalStackLayout { Spacing = Tokens.Space.S6, Padding = new Thickness(Tokens.Space.S8, 0, IsEditable ? Tokens.Space.S2 : Tokens.Space.S8, 0), Children = { label } };
        if (IsEditable)
        {
            var remove = DisplayParts.IconSquare(IconKind.Close, 22, $"Remove {keyword}", () =>
            {
                var list = Keywords?.ToList() ?? [];
                list.Remove(keyword);
                Keywords = list;
                SemanticScreenReader.Announce($"{keyword} removed");
                KeywordRemoved?.Invoke(this, keyword);
            }, framed: false);
            row.Add(remove);
        }
        var chip = new Panel { HeightRequest = Tokens.Dens.ChipCompact, StrokeInk = Tokens.Key.Line, Content = row, Margin = new Thickness(0, 0, Tokens.Space.S6, Tokens.Space.S6) };
        SemanticProperties.SetDescription(label, keyword);
        return chip;
    }

    View AddChip()
    {
        var label = new TextBlock(Tokens.Text.Chip, Tokens.Key.AccentText, "+ " + AddText) { VerticalOptions = LayoutOptions.Center, Margin = new Thickness(Tokens.Space.S8, 0) };
        var plate = new Panel { HeightRequest = Tokens.Dens.ChipCompact, StrokeInk = Tokens.Key.Rule, StrokeDashArray = [2, 2], Content = label };
        var cell = new Cell(plate, c => plate.FillInk = c.Hovered ? Tokens.Key.Surface : null) { Margin = new Thickness(0, 0, Tokens.Space.S6, Tokens.Space.S6) };
        cell.Interaction = c => c.Press(plate);
        cell.Clicked += (_, _) => AddClicked?.Invoke(this, EventArgs.Empty);
        SemanticProperties.SetDescription(cell, $"Add {AddText}");
        return cell;
    }

    protected override void Restyle() { }
}
