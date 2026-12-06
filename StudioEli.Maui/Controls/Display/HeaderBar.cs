// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// HeaderBar is the inverse strip that heads a panel or table (K28, extremo C-06): ink fill, background-coloured
/// Mono 700 10 tracked .22em, padded 9 by 12, with an optional value at the end. A heading for assistive technology.
/// </summary>
public class HeaderBar : ThemedView
{
    public static readonly BindableProperty TextProperty = Prop<HeaderBar, string?>(nameof(Text), null);
    public static readonly BindableProperty ValueProperty = Prop<HeaderBar, string?>(nameof(Value), null);
    public static readonly BindableProperty IsAccentProperty = Prop<HeaderBar, bool>(nameof(IsAccent), false);

    public string? Text { get => (string?)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    /// <summary>A count or code at the end: 12 ROWS.</summary>
    public string? Value { get => (string?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    /// <summary>Accent fill instead of ink: the one live section on a page.</summary>
    public bool IsAccent { get => (bool)GetValue(IsAccentProperty); set => SetValue(IsAccentProperty, value); }

    readonly Panel _bar = new() { StrokeThickness = 0, Padding = new Thickness(Tokens.Space.S12, 9) };
    readonly TextBlock _text = new(Tokens.Text.ExLabel.Tracked(.22));
    readonly TextBlock _value = new(Tokens.Text.ExLabel.Tracked(.22)) { HorizontalOptions = LayoutOptions.End };

    public HeaderBar()
    {
        var grid = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)] };
        grid.Add(_text, 0);
        grid.Add(_value, 1);
        _bar.Content = grid;
        Content = _bar;
        SemanticProperties.SetHeadingLevel(this, SemanticHeadingLevel.Level2);
        Ready();
    }

    protected override void Restyle()
    {
        _bar.FillInk = IsAccent ? Tokens.Key.Accent : Tokens.Key.Ink;
        var on = IsAccent ? Tokens.Key.OnAccent : Tokens.Key.Bg;
        _text.Ink = on;
        _value.Ink = on;
        _text.Text = Text;
        _value.Text = Value;
        _value.IsVisible = !string.IsNullOrEmpty(Value);
        SemanticProperties.SetDescription(this, string.Join(", ", new[] { Text, Value }.Where(s => !string.IsNullOrEmpty(s))));
    }
}
