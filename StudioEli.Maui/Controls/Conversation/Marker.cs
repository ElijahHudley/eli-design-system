// Depends on: Controls/Display/Progress.cs (Spinner)
namespace StudioEli;

public enum MarkerKind
{
    /// <summary>A live status line with a spinner: THINKING, UPLOADING 2 FILES. Announced politely.</summary>
    Status,
    /// <summary>A system note in the thread: a person joined, a booking moved.</summary>
    Note,
    /// <summary>A rule with a centred label: TODAY.</summary>
    Separator,
}

/// <summary>Marker is an inline note in a thread (shared/04b): status line, system note or labelled separator.</summary>
public class Marker : ThemedView
{
    public static readonly BindableProperty KindProperty = Prop<Marker, MarkerKind>(nameof(Kind), MarkerKind.Separator);
    public static readonly BindableProperty TextProperty = Prop<Marker, string>(nameof(Text), "", changed: (m, _, _) => m.Announce());
    public static readonly BindableProperty IsRunningProperty = Prop<Marker, bool>(nameof(IsRunning), true);

    public MarkerKind Kind { get => (MarkerKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }
    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    /// <summary>Status kind only: false stops the spinner and keeps the line.</summary>
    public bool IsRunning { get => (bool)GetValue(IsRunningProperty); set => SetValue(IsRunningProperty, value); }

    readonly Spinner _spinner = new() { Size = 12, VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _status = new(Tokens.Text.Label, Tokens.Key.AccentText) { VerticalOptions = LayoutOptions.Center };
    readonly HorizontalStackLayout _statusRow;
    readonly TextBlock _note = new TextBlock(Tokens.Text.BodyS, Tokens.Key.InkMuted) { HorizontalTextAlignment = TextAlignment.Center }.Wrapping();
    readonly TextBlock _label = new(Tokens.Text.Label, Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.Center };
    readonly Grid _separator;

    public Marker()
    {
        _statusRow = new HorizontalStackLayout { Spacing = Tokens.Space.S8, Children = { _spinner, _status } };
        _separator = new Grid
        {
            ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto), new(GridLength.Star)],
            ColumnSpacing = Tokens.Space.S12,
        };
        _separator.Add(Box.HRule(), 0);
        _separator.Add(_label, 1);
        _separator.Add(Box.HRule(), 2);
        AutomationProperties.SetIsInAccessibleTree(_spinner, false);
        Content = new Grid { Children = { _statusRow, _note, _separator } };
        Ready();
    }

    void Announce()
    {
        if (Kind == MarkerKind.Status && Handler is not null && !string.IsNullOrEmpty(Text))
            SemanticScreenReader.Default.Announce(Text);
    }

    protected override void Restyle()
    {
        var p = Palette;
        _statusRow.IsVisible = Kind == MarkerKind.Status;
        _note.IsVisible = Kind == MarkerKind.Note;
        _separator.IsVisible = Kind == MarkerKind.Separator;

        _status.Text = _note.Text = _label.Text = Text;
        _status.Type = _label.Type = p.IsExtremo ? Tokens.Text.ExLabel : Tokens.Text.Label;
        _status.Ink = IsRunning ? Tokens.Key.AccentText : Tokens.Key.InkMuted;
        _spinner.IsRunning = Kind == MarkerKind.Status && IsRunning;
        _spinner.IsVisible = IsRunning;
        _note.Type = p.IsExtremo ? Tokens.Text.ExMeta : Tokens.Text.BodyS;

        SemanticProperties.SetHeadingLevel(_label, Kind == MarkerKind.Separator ? SemanticHeadingLevel.Level3 : SemanticHeadingLevel.None);
    }
}
