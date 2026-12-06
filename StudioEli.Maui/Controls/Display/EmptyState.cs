// Depends on: Controls/Actions.cs (Button).
using System.Windows.Input;

namespace StudioEli;

/// <summary>
/// EmptyState fills a view that has nothing to show (K29): the count in a dashed square, a display title,
/// a count line and one action. No explanatory paragraph. Read once as a group.
/// </summary>
public class EmptyState : ThemedView
{
    public static readonly BindableProperty TitleProperty = Prop<EmptyState, string?>(nameof(Title), null);
    public static readonly BindableProperty CountProperty = Prop<EmptyState, string?>(nameof(Count), null);
    public static readonly BindableProperty CountLineProperty = Prop<EmptyState, string?>(nameof(CountLine), null);
    public static readonly BindableProperty ActionTextProperty = Prop<EmptyState, string?>(nameof(ActionText), null);
    public static readonly BindableProperty ActionCommandProperty = Prop<EmptyState, ICommand?>(nameof(ActionCommand), null);

    /// <summary>NO REQUESTS. Display type, UPPERCASE.</summary>
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>The number in the dashed square: 0.</summary>
    public string? Count { get => (string?)GetValue(CountProperty); set => SetValue(CountProperty, value); }
    /// <summary>One line of counts: 0 of 412 photos match.</summary>
    public string? CountLine { get => (string?)GetValue(CountLineProperty); set => SetValue(CountLineProperty, value); }
    /// <summary>The one action, a verb.</summary>
    public string? ActionText { get => (string?)GetValue(ActionTextProperty); set => SetValue(ActionTextProperty, value); }
    public ICommand? ActionCommand { get => (ICommand?)GetValue(ActionCommandProperty); set => SetValue(ActionCommandProperty, value); }

    public event EventHandler? ActionClicked;

    readonly Panel _countBox = new() { WidthRequest = 28, HeightRequest = 28, StrokeDashArray = [2, 2], HorizontalOptions = LayoutOptions.Center };
    readonly TextBlock _count = new(Tokens.Text.Label.Tracked(0) with { Weight = 600 }, Tokens.Key.InkFaint) { HorizontalTextAlignment = TextAlignment.Center, HorizontalOptions = LayoutOptions.Center };
    readonly TextBlock _title = new(Tokens.Text.DisplayM) { HorizontalTextAlignment = TextAlignment.Center };
    readonly TextBlock _countLine = new(Tokens.Text.Label, Tokens.Key.InkMuted) { HorizontalTextAlignment = TextAlignment.Center };
    readonly Button _action = new() { Kind = ButtonKind.Primary, Density = Density.Compact, HorizontalOptions = LayoutOptions.Center };
    readonly VerticalStackLayout _stack;

    public EmptyState()
    {
        _title.Wrapping();
        _title.HorizontalOptions = LayoutOptions.Center;
        _countBox.Content = _count;
        DisplayParts.Decorative(_countBox);
        _action.Clicked += (_, _) =>
        {
            ActionClicked?.Invoke(this, EventArgs.Empty);
            if (ActionCommand?.CanExecute(null) == true) ActionCommand.Execute(null);
        };
        _stack = new VerticalStackLayout
        {
            Spacing = Tokens.Space.S12,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Padding = Tokens.Space.S24,
            Children = { _countBox, _title, _countLine, _action },
        };
        Content = _stack;
        Ready();
    }

    protected override void Restyle()
    {
        _countBox.StrokeInk = Tokens.Key.Line;
        _count.Text = Count;
        _countBox.IsVisible = !string.IsNullOrEmpty(Count);
        _title.Text = Title;
        _title.IsVisible = !string.IsNullOrEmpty(Title);
        _countLine.Text = CountLine;
        _countLine.IsVisible = !string.IsNullOrEmpty(CountLine);
        _action.Text = ActionText ?? "";
        _action.IsVisible = !string.IsNullOrEmpty(ActionText);
    }
}
