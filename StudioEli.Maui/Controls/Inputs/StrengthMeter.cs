// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// StrengthMeter shows password strength under a field (M05): four 3 px segments filled up to Score in accent,
/// and a word label in accent-text. Score 0 is empty with no label.
/// </summary>
public class StrengthMeter : ThemedView
{
    public static readonly BindableProperty ScoreProperty = Prop<StrengthMeter, int>(nameof(Score), 0);
    public static readonly BindableProperty LabelsProperty = Prop<StrengthMeter, IList<string>?>(nameof(Labels), null);

    /// <summary>0 to 4.</summary>
    public int Score { get => (int)GetValue(ScoreProperty); set => SetValue(ScoreProperty, value); }
    /// <summary>Words for scores 1 to 4. Default WEAK, FAIR, GOOD, STRONG.</summary>
    public IList<string>? Labels { get => (IList<string>?)GetValue(LabelsProperty); set => SetValue(LabelsProperty, value); }

    static readonly string[] DefaultLabels = ["WEAK", "FAIR", "GOOD", "STRONG"];

    readonly Box[] _segments = new Box[4];
    readonly TextBlock _label = new(Tokens.Text.Label, Tokens.Key.AccentText) { HorizontalTextAlignment = TextAlignment.End, VerticalOptions = LayoutOptions.Center };

    public StrengthMeter()
    {
        var bars = new Grid { ColumnSpacing = Tokens.Space.S4, VerticalOptions = LayoutOptions.Center };
        for (var i = 0; i < 4; i++)
        {
            bars.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            _segments[i] = new Box(Tokens.Key.Rule) { HeightRequest = Tokens.Stroke.Indicator + 1 };
            bars.Add(_segments[i], i);
        }
        var row = new Grid { ColumnDefinitions = [new(GridLength.Star), new(64)], ColumnSpacing = Tokens.Space.S12 };
        row.Add(bars, 0);
        row.Add(_label, 1);
        Content = row;
        Ready();
    }

    /// <summary>A rough 0–4 score: length, then character classes. Apps with a real estimator should set Score themselves.</summary>
    public static int Estimate(string? password)
    {
        if (string.IsNullOrEmpty(password)) return 0;
        var classes = (password.Any(char.IsLower) ? 1 : 0) + (password.Any(char.IsUpper) ? 1 : 0)
            + (password.Any(char.IsDigit) ? 1 : 0) + (password.Any(c => !char.IsLetterOrDigit(c)) ? 1 : 0);
        var score = password.Length < 8 ? 1 : password.Length < 12 ? 2 : 3;
        if (classes >= 3) score++;
        return Math.Clamp(score, 1, 4);
    }

    protected override void Restyle()
    {
        var score = Math.Clamp(Score, 0, 4);
        for (var i = 0; i < 4; i++) _segments[i].Ink = i < score ? Tokens.Key.Accent : Tokens.Key.Rule;
        var labels = Labels is { Count: >= 4 } l ? l : DefaultLabels;
        _label.Type = Palette.IsExtremo ? Tokens.Text.ExLabel : Tokens.Text.Label;
        _label.Text = score > 0 ? labels[score - 1] : "";
        SemanticProperties.SetDescription(this, score > 0 ? $"Strength {labels[score - 1]}" : "Strength");
    }
}
