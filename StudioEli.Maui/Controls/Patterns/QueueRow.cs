// Depends on: Controls/Kit.cs, Controls/Display/Progress.cs, Controls/Feedback.cs (Status, StatusChip).
using System.Windows.Input;

namespace StudioEli;

/// <summary>
/// QueueRow is one job in an export, upload or deploy queue (T26, D06): a code, the title over a meta line, the job's
/// 2 px progress (indeterminate while Progress is null), its status chip and a cancel square. Failed jobs show a retry
/// action. Status changes are announced politely.
/// </summary>
public class QueueRow : ThemedView
{
    public static readonly BindableProperty CodeProperty = Prop<QueueRow, string?>(nameof(Code), null);
    public static readonly BindableProperty TitleProperty = Prop<QueueRow, string?>(nameof(Title), null);
    public static readonly BindableProperty MetaProperty = Prop<QueueRow, string?>(nameof(Meta), null);
    public static readonly BindableProperty ProgressProperty = Prop<QueueRow, double?>(nameof(Progress), 0d);
    public static readonly BindableProperty StatusProperty = Prop<QueueRow, Status>(nameof(Status), Status.Pending,
        changed: (r, o, n) => { if (o != n) r._announce = true; });
    public static readonly BindableProperty StatusTextProperty = Prop<QueueRow, string?>(nameof(StatusText), null,
        changed: (r, o, n) => { if (o != n) r._announce = true; });
    public static readonly BindableProperty CancelCommandProperty = Prop<QueueRow, ICommand?>(nameof(CancelCommand), null);
    public static readonly BindableProperty RetryCommandProperty = Prop<QueueRow, ICommand?>(nameof(RetryCommand), null);

    public string? Code { get => (string?)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>48 FRAMES · JPG · 1.2 GB.</summary>
    public string? Meta { get => (string?)GetValue(MetaProperty); set => SetValue(MetaProperty, value); }
    /// <summary>0 to 1, or null while the length is unknown.</summary>
    public double? Progress { get => (double?)GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }
    public Status Status { get => (Status)GetValue(StatusProperty); set => SetValue(StatusProperty, value); }
    /// <summary>The status word: QUEUED, EXPORTING, DONE, FAILED.</summary>
    public string? StatusText { get => (string?)GetValue(StatusTextProperty); set => SetValue(StatusTextProperty, value); }
    /// <summary>Runs from the cancel square, shown while the job is queued or running.</summary>
    public ICommand? CancelCommand { get => (ICommand?)GetValue(CancelCommandProperty); set => SetValue(CancelCommandProperty, value); }
    /// <summary>Runs from the retry action, shown when the job failed.</summary>
    public ICommand? RetryCommand { get => (ICommand?)GetValue(RetryCommandProperty); set => SetValue(RetryCommandProperty, value); }

    public event EventHandler? CancelClicked;
    public event EventHandler? RetryClicked;

    readonly TextBlock _code = new(Tokens.Text.Meta, Tokens.Key.InkFaint) { VerticalOptions = LayoutOptions.Center, WidthRequest = 56 };
    readonly TextBlock _title = new(Tokens.Text.Value) { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    readonly TextBlock _meta = new(Tokens.Text.Meta, Tokens.Key.InkMuted) { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    readonly Progress _progress = new() { Label = "Job" };
    readonly StatusChip _status = new() { VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _retryText = new(Tokens.Text.Label);
    readonly Cell _retry;
    readonly Cell _cancel;
    bool _announce;

    public QueueRow()
    {
        _retryText.Text = "Retry";
        _retry = DisplayParts.TextAction(_retryText, () =>
        {
            RetryClicked?.Invoke(this, EventArgs.Empty);
            if (RetryCommand?.CanExecute(null) == true) RetryCommand.Execute(null);
        });
        _cancel = DisplayParts.IconSquare(IconKind.Close, 28, "Cancel", () =>
        {
            CancelClicked?.Invoke(this, EventArgs.Empty);
            if (CancelCommand?.CanExecute(null) == true) CancelCommand.Execute(null);
        });
        var text = new VerticalStackLayout { Spacing = Tokens.Space.S2, VerticalOptions = LayoutOptions.Center, Children = { _title, _meta, _progress } };
        _progress.Margin = new Thickness(0, Tokens.Space.S6, 0, 0);
        var grid = new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto)],
            ColumnSpacing = Tokens.Space.S12,
            Padding = new Thickness(Tokens.Space.S12, Tokens.Space.S12),
        };
        grid.Add(_code, 0);
        grid.Add(text, 1);
        grid.Add(_status, 2);
        grid.Add(_retry, 3);
        grid.Add(_cancel, 4);
        Content = new Grid { Children = { grid, Box.HRule(Tokens.Key.RuleFaint) } };
        Ready();
    }

    protected override void Restyle()
    {
        var done = Status == Status.Live;
        var failed = Status == Status.Error;
        _code.Text = Code;
        _code.IsVisible = !string.IsNullOrEmpty(Code);
        _title.Text = Title;
        _meta.Text = Meta;
        _meta.IsVisible = !string.IsNullOrEmpty(Meta);
        _progress.Mode = Progress is null && !done && !failed ? ProgressMode.Indeterminate : ProgressMode.Determinate;
        _progress.Value = done ? 1 : Progress ?? 0;
        _progress.Ink = failed ? Tokens.Key.StatusError : done ? Tokens.Key.StatusLive : Tokens.Key.Accent;
        _progress.Label = Title;
        var word = StatusText ?? Status switch { Status.Live => "Done", Status.Warn => "Paused", Status.Error => "Failed", _ => "Queued" };
        _status.Text = word;
        _status.Status = Status;
        _retry.IsVisible = failed;
        _cancel.IsVisible = !done && !failed;
        SemanticProperties.SetDescription(this, string.Join(", ", new[] { Title, Meta, word }.Where(s => !string.IsNullOrEmpty(s))));
        if (_announce && IsLoaded)
        {
            _announce = false;
            SemanticScreenReader.Announce($"{Title}, {word}");
        }
        _announce = false;
    }
}
