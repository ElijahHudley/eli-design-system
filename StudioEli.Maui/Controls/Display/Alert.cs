// Depends on: Controls/Kit.cs, Controls/Feedback.cs (Status).
using System.Windows.Input;

namespace StudioEli;

/// <summary>
/// Alert states a condition inline (K33): a 2 px status edge, a status square and the status word, a title, an
/// optional message, one action and an optional close. The word carries the status; the colour is secondary.
/// Errors and warnings are announced when they appear.
/// </summary>
public class Alert : ThemedView
{
    public static readonly BindableProperty StatusProperty = Prop<Alert, Status>(nameof(Status), Status.Warn);
    public static readonly BindableProperty StatusTextProperty = Prop<Alert, string?>(nameof(StatusText), null);
    public static readonly BindableProperty TitleProperty = Prop<Alert, string?>(nameof(Title), null);
    public static readonly BindableProperty MessageProperty = Prop<Alert, string?>(nameof(Message), null);
    public static readonly BindableProperty ActionTextProperty = Prop<Alert, string?>(nameof(ActionText), null);
    public static readonly BindableProperty ActionCommandProperty = Prop<Alert, ICommand?>(nameof(ActionCommand), null);
    public static readonly BindableProperty IsDismissibleProperty = Prop<Alert, bool>(nameof(IsDismissible), false);

    public Status Status { get => (Status)GetValue(StatusProperty); set => SetValue(StatusProperty, value); }
    /// <summary>The status word. Defaults to LIVE, PENDING, WARN or ERROR.</summary>
    public string? StatusText { get => (string?)GetValue(StatusTextProperty); set => SetValue(StatusTextProperty, value); }
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Message { get => (string?)GetValue(MessageProperty); set => SetValue(MessageProperty, value); }
    public string? ActionText { get => (string?)GetValue(ActionTextProperty); set => SetValue(ActionTextProperty, value); }
    public ICommand? ActionCommand { get => (ICommand?)GetValue(ActionCommandProperty); set => SetValue(ActionCommandProperty, value); }
    public bool IsDismissible { get => (bool)GetValue(IsDismissibleProperty); set => SetValue(IsDismissibleProperty, value); }

    public event EventHandler? ActionClicked;
    /// <summary>The close was pressed. The alert hides itself.</summary>
    public event EventHandler? Dismissed;

    private protected readonly Panel Plate = new();
    readonly Box _edge = new() { WidthRequest = Tokens.Stroke.Indicator, HorizontalOptions = LayoutOptions.Start };
    readonly Box _square = DisplayParts.Square(Tokens.Key.StatusWarn);
    readonly TextBlock _status = new(Tokens.Text.Label);
    readonly TextBlock _title = new(Tokens.Text.Value);
    readonly TextBlock _message = new(Tokens.Text.BodyS, Tokens.Key.InkMuted);
    readonly TextBlock _actionText = new(Tokens.Text.Label);
    readonly Cell _action;
    readonly Cell _close;
    private protected readonly Grid Body = new()
    {
        ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)],
        ColumnSpacing = Tokens.Space.S16,
        Padding = new Thickness(Tokens.Space.S16, Tokens.Space.S12, Tokens.Space.S8, Tokens.Space.S12),
    };
    bool _announced;

    public Alert()
    {
        _title.Wrapping();
        _message.Wrapping();
        _action = DisplayParts.TextAction(_actionText, () =>
        {
            ActionClicked?.Invoke(this, EventArgs.Empty);
            if (ActionCommand?.CanExecute(null) == true) ActionCommand.Execute(null);
        });
        _close = DisplayParts.IconSquare(IconKind.Close, 28, "Dismiss", () =>
        {
            IsVisible = false;
            Dismissed?.Invoke(this, EventArgs.Empty);
        });
        var head = new HorizontalStackLayout { Spacing = Tokens.Space.S8, Children = { _square, _status } };
        var text = new VerticalStackLayout { Spacing = Tokens.Space.S4, Children = { head, _title, _message } };
        Body.Add(text, 0);
        Body.Add(_action, 1);
        Body.Add(_close, 2);
        Plate.Content = new Grid { Children = { Body, _edge } };
        Content = Plate;
        Loaded += (_, _) => Announce();
        Ready();
    }

    void Announce()
    {
        if (_announced || Status is not (Status.Error or Status.Warn) || !IsVisible) return;
        _announced = true;
        SemanticScreenReader.Announce(string.Join(", ", new[] { _status.Text, Title, Message }.Where(s => !string.IsNullOrEmpty(s))));
    }

    protected override void Restyle()
    {
        var key = Status.Key();
        _edge.Ink = key;
        _square.Ink = key;
        _status.Text = StatusText ?? Status switch { Status.Live => "Live", Status.Pending => "Pending", Status.Warn => "Warn", _ => "Error" };
        _status.Ink = Status switch
        {
            Status.Live => Tokens.Key.StatusLiveText,
            Status.Warn => Tokens.Key.StatusWarnText,
            Status.Error => Tokens.Key.StatusErrorText,
            _ => Tokens.Key.InkMuted,
        };
        _title.Text = Title;
        _title.IsVisible = !string.IsNullOrEmpty(Title);
        _message.Text = Message;
        _message.IsVisible = !string.IsNullOrEmpty(Message);
        _actionText.Text = ActionText;
        _action.IsVisible = !string.IsNullOrEmpty(ActionText);
        _close.IsVisible = IsDismissible;
        Plate.StrokeInk = Tokens.Key.Line;
        Plate.FillInk = Tokens.Key.Surface;
        SemanticProperties.SetDescription(_action, ActionText ?? "");
    }
}

/// <summary>
/// Banner is the full-width alert (K33) that sits under an app bar: no frame, a bottom rule, the same status edge,
/// word, title and action. Use it for conditions that hold across a whole view: offline, read only, sync paused.
/// </summary>
public class Banner : Alert
{
    public Banner()
    {
        Plate.StrokeThickness = 0;
        Body.Padding = new Thickness(Tokens.Space.S16, Tokens.Space.S10, Tokens.Space.S8, Tokens.Space.S10);
        Plate.Content = new Grid { Children = { (View)Plate.Content!, Box.HRule() } };
    }
}
