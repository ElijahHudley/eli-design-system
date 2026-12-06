// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// PipelineRail shows the steps of a flow and where the user is (T20, M06): equal segments, each a 3 px bar over a
/// tracked label. Done and current steps fill accent with accent-text labels; later steps are rule and ink-muted.
/// Done steps can be pressed to go back. Read as "Step 2 of 3, Date".
/// </summary>
public class PipelineRail : ThemedView
{
    public static readonly BindableProperty StepsProperty = Prop<PipelineRail, IList<string>?>(nameof(Steps), null, structure: true);
    public static readonly BindableProperty CurrentProperty = Prop<PipelineRail, int>(nameof(Current), 0, BindingMode.TwoWay,
        changed: (r, _, n) => r.CurrentChanged?.Invoke(r, n));

    public IList<string>? Steps { get => (IList<string>?)GetValue(StepsProperty); set => SetValue(StepsProperty, value); }
    /// <summary>The zero-based current step.</summary>
    public int Current { get => (int)GetValue(CurrentProperty); set => SetValue(CurrentProperty, value); }

    /// <summary>A done step was pressed and became current.</summary>
    public event EventHandler<int>? CurrentChanged;

    readonly Grid _grid = new() { ColumnSpacing = Tokens.Space.S8 };
    readonly List<(Box Bar, TextBlock Label, Cell Cell)> _parts = [];

    public PipelineRail()
    {
        Content = _grid;
        Ready();
    }

    protected override void Rebuild()
    {
        _grid.Clear();
        _parts.Clear();
        var steps = Steps ?? [];
        _grid.ColumnDefinitions = [.. steps.Select(_ => new ColumnDefinition(GridLength.Star))];
        for (var i = 0; i < steps.Count; i++)
        {
            var bar = new Box(Tokens.Key.Rule) { HeightRequest = Tokens.Stroke.IndicatorStrong };
            var label = new TextBlock(Tokens.Text.Label, null, steps[i]);
            var stack = new VerticalStackLayout { Spacing = Tokens.Space.S10, Children = { bar, label } };
            var index = i;
            var cell = new Cell(stack);
            cell.Interaction = c => c.Press(stack);
            cell.Clicked += (_, _) => { if (index < Current) Current = index; };
            _grid.Add(cell, i);
            _parts.Add((bar, label, cell));
        }
    }

    protected override void Restyle()
    {
        var steps = Steps ?? [];
        for (var i = 0; i < _parts.Count; i++)
        {
            var (bar, label, cell) = _parts[i];
            var reached = i <= Current;
            bar.Ink = reached ? Tokens.Key.Accent : Tokens.Key.Rule;
            label.Ink = reached ? Tokens.Key.AccentText : Tokens.Key.InkMuted;
            label.Type = i == Current ? Tokens.Text.Label with { Weight = 700 } : Tokens.Text.Label;
            cell.InputTransparent = i >= Current;
            SemanticProperties.SetDescription(cell, $"Step {i + 1} of {steps.Count}, {steps[i]}");
            SemanticProperties.SetHint(cell, i < Current ? "Done" : i == Current ? "Current" : "");
        }
    }
}
