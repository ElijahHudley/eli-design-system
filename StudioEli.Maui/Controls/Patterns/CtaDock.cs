// Depends on: Controls/Actions.cs (Button).
namespace StudioEli;

/// <summary>
/// CtaDock pins the one primary action to the foot of a phone view (P04): a bg strip over a hairline with an optional
/// summary on the start side (3 SELECTED · 42 MB) and a primary button, 56 tall. Hidden when Text is empty.
/// </summary>
public class CtaDock : ThemedView
{
    public static readonly BindableProperty TextProperty = Prop<CtaDock, string?>(nameof(Text), null);
    public static readonly BindableProperty SummaryProperty = Prop<CtaDock, string?>(nameof(Summary), null);
    public static readonly BindableProperty SecondaryTextProperty = Prop<CtaDock, string?>(nameof(SecondaryText), null);

    public string? Text { get => (string?)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public string? Summary { get => (string?)GetValue(SummaryProperty); set => SetValue(SummaryProperty, value); }
    /// <summary>A ghost action beside the primary: Clear.</summary>
    public string? SecondaryText { get => (string?)GetValue(SecondaryTextProperty); set => SetValue(SecondaryTextProperty, value); }

    public event EventHandler? Clicked;
    public event EventHandler? SecondaryClicked;

    readonly TextBlock _summary = new(Tokens.Text.Label, Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.Center };
    readonly Button _primary = new() { Kind = ButtonKind.Primary };
    readonly Button _secondary = new() { Kind = ButtonKind.Ghost };
    readonly Grid _body;

    public CtaDock()
    {
        _primary.Clicked += (_, _) => Clicked?.Invoke(this, EventArgs.Empty);
        _secondary.Clicked += (_, _) => SecondaryClicked?.Invoke(this, EventArgs.Empty);
        _body = new Grid
        {
            ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)],
            ColumnSpacing = Tokens.Space.S8,
            Padding = new Thickness(Tokens.Space.S16, Tokens.Space.S12),
        };
        _body.Add(_summary, 0);
        _body.Add(_secondary, 1);
        _body.Add(_primary, 2);
        Content = new Grid { Children = { new Box(Tokens.Key.Bg), _body, new Box(Tokens.Key.Rule) { HeightRequest = Tokens.Stroke.Hairline, VerticalOptions = LayoutOptions.Start } } };
        VerticalOptions = LayoutOptions.End;
        Ready();
    }

    protected override void Restyle()
    {
        IsVisible = !string.IsNullOrEmpty(Text);
        _primary.Text = Text ?? "";
        _summary.Text = Summary;
        _secondary.Text = SecondaryText ?? "";
        _secondary.IsVisible = !string.IsNullOrEmpty(SecondaryText);
        // Without a summary the primary takes the width.
        _primary.HorizontalOptions = string.IsNullOrEmpty(Summary) && string.IsNullOrEmpty(SecondaryText) ? LayoutOptions.Fill : LayoutOptions.End;
        Grid.SetColumn(_primary, string.IsNullOrEmpty(Summary) && string.IsNullOrEmpty(SecondaryText) ? 0 : 2);
        Grid.SetColumnSpan(_primary, string.IsNullOrEmpty(Summary) && string.IsNullOrEmpty(SecondaryText) ? 3 : 1);
    }
}

/// <summary>
/// CtaBand closes a page with one call to action (P04, W06–W08): a display line set large (BOOK A SITTING.) and a
/// square accent button with an arrow at the end. A hairline above. The arrow button's name is the line itself.
/// </summary>
public class CtaBand : Pressable
{
    public static readonly BindableProperty TextProperty = Prop<CtaBand, string?>(nameof(Text), null);
    public static readonly BindableProperty IsInverseProperty = Prop<CtaBand, bool>(nameof(IsInverse), false);

    public string? Text { get => (string?)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    /// <summary>Ink ground with bg text, for the band above a dark footer.</summary>
    public bool IsInverse { get => (bool)GetValue(IsInverseProperty); set => SetValue(IsInverseProperty, value); }

    readonly Box _ground = new(null);
    readonly TextBlock _text = new(Tokens.Text.DisplayPage) { VerticalOptions = LayoutOptions.End };
    readonly Panel _square = new() { StrokeThickness = 0, FillInk = Tokens.Key.Accent, WidthRequest = 60, HeightRequest = 60, VerticalOptions = LayoutOptions.End };
    readonly TextBlock _arrow = new(Tokens.Text.DisplayM, Tokens.Key.OnAccent, "→") { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };

    public CtaBand()
    {
        _text.Wrapping();
        _square.Content = _arrow;
        var grid = new Grid
        {
            ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)],
            ColumnSpacing = Tokens.Space.S24,
            Padding = new Thickness(Tokens.Space.S24, Tokens.Space.S48),
        };
        grid.Add(_text, 0);
        grid.Add(_square, 1);
        DisplayParts.Decorative(_square);
        Content = new Grid { Children = { _ground, grid, new Box(Tokens.Key.Line) { HeightRequest = Tokens.Stroke.Hairline, VerticalOptions = LayoutOptions.Start } } };
        Ready();
    }

    protected override void OnInteraction(bool pressChanged, bool hoverChanged) => Feedback(_square, icon: true);

    protected override void Restyle()
    {
        var p = Palette;
        _text.Text = Text;
        _text.Type = p.IsExtremo ? Tokens.Text.ExDisplayL : Tokens.Text.DisplayPage;
        _ground.Ink = IsInverse ? Tokens.Key.InverseBg : null;
        _ground.IsVisible = IsInverse;
        _text.Ink = IsInverse ? Tokens.Key.Bg : Tokens.Key.Ink;
        _square.FillInk = IsHovered ? Tokens.Key.Ink : Tokens.Key.Accent;
        _arrow.Ink = IsHovered ? Tokens.Key.Bg : Tokens.Key.OnAccent;
        SemanticProperties.SetDescription(this, Text ?? "");
    }
}
