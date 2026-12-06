// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>One step of a ProcessSpine.</summary>
public sealed record ProcessStep(string Title, string? Body = null);

/// <summary>
/// ProcessSpine lists how the work goes (T19, W08): a 1 px accent spine down the start edge with a framed square node
/// at each step, then the two-digit index, the step title in display type and its one or two lines of body, each step
/// closed by a hairline. Read as an ordered list.
/// </summary>
public class ProcessSpine : ThemedView
{
    public static readonly BindableProperty StepsProperty = Prop<ProcessSpine, IList<ProcessStep>?>(nameof(Steps), null, structure: true);

    public IList<ProcessStep>? Steps { get => (IList<ProcessStep>?)GetValue(StepsProperty); set => SetValue(StepsProperty, value); }

    readonly VerticalStackLayout _rows = [];
    readonly Box _spine = new(Tokens.Key.Accent) { WidthRequest = Tokens.Stroke.Hairline, HorizontalOptions = LayoutOptions.Start, Margin = new Thickness(5, 0, 0, 0) };
    readonly List<TextBlock> _titles = [];

    public ProcessSpine()
    {
        Content = new Grid { Children = { _spine, _rows } };
        Ready();
    }

    protected override void Rebuild()
    {
        _rows.Clear();
        _titles.Clear();
        var steps = Steps ?? [];
        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            var node = new Panel { StrokeInk = Tokens.Key.Accent, FillInk = Tokens.Key.Bg, WidthRequest = 11, HeightRequest = 11, VerticalOptions = LayoutOptions.Start, Margin = new Thickness(0, 4, 0, 0) };
            node.Content = new Box(Tokens.Key.Accent) { WidthRequest = 3, HeightRequest = 3, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
            DisplayParts.Decorative(node);
            var index = new TextBlock(Tokens.Text.Meta, Tokens.Key.AccentText, $"{i + 1:00}") { VerticalOptions = LayoutOptions.Start, Margin = new Thickness(0, 5, 0, 0) };
            var title = new TextBlock(Tokens.Text.DisplayM.At(22)) { VerticalOptions = LayoutOptions.Start };
            title.Text = step.Title;
            _titles.Add(title);
            var body = new TextBlock(Tokens.Text.Meta.Tracked(0), Tokens.Key.InkMuted, step.Body).Wrapping();
            body.IsVisible = !string.IsNullOrEmpty(step.Body);
            var row = new Grid
            {
                ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(new GridLength(1.1, GridUnitType.Star)), new(new GridLength(2, GridUnitType.Star))],
                ColumnSpacing = Tokens.Space.S12,
                Padding = new Thickness(0, Tokens.Space.S16),
            };
            row.Add(node, 0);
            row.Add(index, 1);
            row.Add(title, 2);
            row.Add(body, 3);
            var line = Box.HRule();
            line.Margin = new Thickness(Tokens.Space.S22, 0, 0, 0);
            var item = new Grid { Children = { row, line } };
            SemanticProperties.SetDescription(item, $"Step {i + 1} of {steps.Count}, {step.Title}{(string.IsNullOrEmpty(step.Body) ? "" : ", " + step.Body)}");
            AutomationProperties.SetIsInAccessibleTree(item, true);
            _rows.Add(item);
        }
    }

    protected override void Restyle()
    {
        var type = Palette.IsExtremo ? Tokens.Text.ExCardTitle.At(18) : Tokens.Text.DisplayM.At(22);
        foreach (var t in _titles) t.Type = type;
    }
}
