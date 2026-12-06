// Depends on: Controls/Inputs/KeyInput.cs
namespace StudioEli;

/// <summary>
/// Stepper shows where a person is in a short sequence (K17): one 2 px bar and label per step, accent up to the
/// current step. Done steps can be pressed to go back. Not MAUI's numeric Stepper.
/// </summary>
public class Stepper : ThemedView
{
    public static readonly BindableProperty StepsProperty = Prop<Stepper, IList<string>?>(nameof(Steps), null, structure: true);
    public static readonly BindableProperty CurrentProperty = Prop<Stepper, int>(nameof(Current), 0, BindingMode.TwoWay,
        changed: (s, _, n) => s.CurrentChanged?.Invoke(s, n));
    public static readonly BindableProperty AllowsBackProperty = Prop<Stepper, bool>(nameof(AllowsBack), true);

    public IList<string>? Steps { get => (IList<string>?)GetValue(StepsProperty); set => SetValue(StepsProperty, value); }
    /// <summary>Index of the current step.</summary>
    public int Current { get => (int)GetValue(CurrentProperty); set => SetValue(CurrentProperty, value); }
    /// <summary>When true, pressing a done step makes it current. FormSteps turns this on.</summary>
    public bool AllowsBack { get => (bool)GetValue(AllowsBackProperty); set => SetValue(AllowsBackProperty, value); }

    public event EventHandler<int>? CurrentChanged;
    /// <summary>A step was pressed. Raised for every step; Current moves only for a done step when AllowsBack.</summary>
    public event EventHandler<int>? StepPressed;

    readonly Grid _grid = new() { ColumnSpacing = Tokens.Space.S8 };
    readonly List<(Cell Cell, Box Bar, TextBlock Label)> _steps = [];

    public Stepper()
    {
        Content = _grid;
        Ready();
    }

    protected override void Rebuild()
    {
        _grid.Clear();
        _grid.ColumnDefinitions.Clear();
        _steps.Clear();
        var steps = Steps ?? [];
        for (var i = 0; i < steps.Count; i++)
        {
            var index = i;
            _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            var bar = new Box { HeightRequest = 3 };
            var label = new TextBlock(Tokens.Text.Label, Tokens.Key.InkMuted, steps[i]);
            var cell = new Cell(new VerticalStackLayout { Spacing = Tokens.Space.S10, Padding = new Thickness(0, 0, 0, Tokens.Space.S4), Children = { bar, label } });
            cell.Clicked += (_, _) =>
            {
                StepPressed?.Invoke(this, index);
                if (AllowsBack && index < Current) Current = index;
            };
            _grid.Add(cell, i);
            _steps.Add((cell, bar, label));
        }
    }

    protected override void Restyle()
    {
        var p = Palette;
        for (var i = 0; i < _steps.Count; i++)
        {
            var (cell, bar, label) = _steps[i];
            var reached = i <= Current;
            bar.Ink = reached && IsEnabled ? Tokens.Key.Accent : Tokens.Key.Rule;
            label.Type = p.IsExtremo ? Tokens.Text.ExLabel : Tokens.Text.Label;
            label.Ink = !IsEnabled ? Tokens.Key.InkFaint : reached ? Tokens.Key.AccentText : Tokens.Key.InkMuted;
            cell.InputTransparent = !(AllowsBack && i < Current);
            var state = i < Current ? "done" : i == Current ? "current" : "";
            SemanticProperties.SetDescription(cell, $"Step {i + 1} of {_steps.Count}, {label.Text}");
            SemanticProperties.SetHint(cell, state);
        }
    }
}
