// Depends on: Controls/Kit.cs.
namespace StudioEli;

/// <summary>
/// CodeBlock shows source or a diff (K38): a surface ground under a rule-framed header strip with the file name and a
/// copy action, faint line numbers, Mono 12 at 1.6, and horizontal scroll instead of wrapping. Syntax colour uses only
/// ink, ink-muted (comments) and accent-text (strings). Diff lines take a 2 px status edge and keep their + or − sign.
/// Lines are not virtualised: for listings up to a few hundred lines.
/// </summary>
public class CodeBlock : ThemedView
{
    public static readonly BindableProperty CodeProperty = Prop<CodeBlock, string?>(nameof(Code), null, structure: true);
    public static readonly BindableProperty FileNameProperty = Prop<CodeBlock, string?>(nameof(FileName), null);
    public static readonly BindableProperty IsDiffProperty = Prop<CodeBlock, bool>(nameof(IsDiff), false, structure: true);
    public static readonly BindableProperty ShowsLineNumbersProperty = Prop<CodeBlock, bool>(nameof(ShowsLineNumbers), true, structure: true);
    public static readonly BindableProperty CopyTextProperty = Prop<CodeBlock, string>(nameof(CopyText), "Copy");
    public static readonly BindableProperty CopiedTextProperty = Prop<CodeBlock, string>(nameof(CopiedText), "Copied");

    public string? Code { get => (string?)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    public string? FileName { get => (string?)GetValue(FileNameProperty); set => SetValue(FileNameProperty, value); }
    /// <summary>Lines starting with + are additions, with - removals.</summary>
    public bool IsDiff { get => (bool)GetValue(IsDiffProperty); set => SetValue(IsDiffProperty, value); }
    public bool ShowsLineNumbers { get => (bool)GetValue(ShowsLineNumbersProperty); set => SetValue(ShowsLineNumbersProperty, value); }
    public string CopyText { get => (string)GetValue(CopyTextProperty); set => SetValue(CopyTextProperty, value); }
    public string CopiedText { get => (string)GetValue(CopiedTextProperty); set => SetValue(CopiedTextProperty, value); }

    readonly Panel _frame = new() { FillInk = Tokens.Key.Surface };
    readonly TextBlock _file = new(Tokens.Text.Meta, Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _copy = new(Tokens.Text.Meta);
    readonly Cell _copyCell;
    readonly VerticalStackLayout _lines = new() { Padding = new Thickness(0, Tokens.Space.S12) };
    readonly List<(TextBlock Text, string Source, int Kind)> _rendered = [];
    CancellationTokenSource? _copyReset;

    public CodeBlock()
    {
        _copyCell = DisplayParts.TextAction(_copy, () => _ = CopyAsync(Unloading()));
        var head = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], Padding = new Thickness(Tokens.Space.S12, 0), HeightRequest = 32 };
        head.Add(_file, 0);
        head.Add(_copyCell, 1);
        var scroll = new ScrollView { Orientation = ScrollOrientation.Horizontal, Content = _lines, HorizontalScrollBarVisibility = ScrollBarVisibility.Default };
        _frame.Content = new VerticalStackLayout { Children = { head, Box.HRule(), scroll } };
        Content = _frame;
        Unloaded += (_, _) => _copyReset?.Cancel();
        Ready();
    }

    CancellationToken Unloading()
    {
        _copyReset?.Cancel();
        _copyReset = new CancellationTokenSource();
        return _copyReset.Token;
    }

    async Task CopyAsync(CancellationToken ct)
    {
        try
        {
            await Clipboard.Default.SetTextAsync(Code ?? "");
            ct.ThrowIfCancellationRequested();
            _copy.Text = CopiedText;
            SemanticScreenReader.Announce(CopiedText);
            await Task.Delay(1600, ct);
            _copy.Text = CopyText;
        }
        catch (OperationCanceledException) { }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            _copy.Text = CopyText;
        }
    }

    protected override void Rebuild()
    {
        _lines.Clear();
        _rendered.Clear();
        var lines = (Code ?? "").Replace("\r\n", "\n").Split('\n');
        var width = lines.Length.ToString(System.Globalization.CultureInfo.InvariantCulture).Length;
        for (var i = 0; i < lines.Length; i++)
        {
            var source = lines[i];
            var kind = IsDiff && source.StartsWith('+') ? 1 : IsDiff && source.StartsWith('-') ? -1 : 0;
            if (kind < 0) source = "−" + source[1..];
            var row = new Grid
            {
                ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Auto)],
                ColumnSpacing = Tokens.Space.S16,
                Padding = new Thickness(Tokens.Space.S12, 0, Tokens.Space.S24, 0),
            };
            if (kind != 0) row.Add(new Box(kind > 0 ? Tokens.Key.StatusLive : Tokens.Key.StatusError) { WidthRequest = Tokens.Stroke.Indicator, HorizontalOptions = LayoutOptions.Start, Margin = new Thickness(-Tokens.Space.S12, 0, 0, 0) }, 0);
            if (ShowsLineNumbers)
            {
                var number = new TextBlock(Tokens.Text.BodyS, Tokens.Key.InkFaint, (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(width))
                {
                    LineBreakMode = LineBreakMode.NoWrap,
                };
                DisplayParts.Decorative(number);
                row.Add(number, 0);
            }
            var text = new TextBlock(Tokens.Text.BodyS) { LineBreakMode = LineBreakMode.NoWrap };
            row.Add(text, 1);
            _lines.Add(row);
            _rendered.Add((text, source, kind));
        }
    }

    protected override void Restyle()
    {
        var p = Palette;
        _file.Text = FileName;
        _copy.Text = CopyText;
        SemanticProperties.SetDescription(_copyCell, CopyText);
        foreach (var (text, source, kind) in _rendered)
        {
            var spans = new FormattedString();
            foreach (var (part, role) in Tokenise(source))
                spans.Spans.Add(new Span { Text = part, TextColor = role switch { 1 => p.InkMuted, 2 => p.AccentText, _ => p.Ink } });
            text.FormattedText = spans;
            SemanticProperties.SetDescription(text, kind switch { 1 => "Added: ", -1 => "Removed: ", _ => "" } + source);
        }
    }

    /// <summary>Splits a line into plain (0), comment (1) and string (2) runs. Deliberately small: three colours only.</summary>
    static IEnumerable<(string, int)> Tokenise(string line)
    {
        var start = 0;
        var i = 0;
        while (i < line.Length)
        {
            var c = line[i];
            var comment = (c == '/' && i + 1 < line.Length && line[i + 1] == '/') || (c == '#' && (i == 0 || char.IsWhiteSpace(line[i - 1])));
            if (comment)
            {
                if (i > start) yield return (line[start..i], 0);
                yield return (line[i..], 1);
                yield break;
            }
            if (c is '"' or '\'')
            {
                if (i > start) yield return (line[start..i], 0);
                var end = i + 1;
                while (end < line.Length && line[end] != c) end += line[end] == '\\' ? 2 : 1;
                end = Math.Min(line.Length, end + 1);
                yield return (line[i..end], 2);
                start = i = end;
                continue;
            }
            i++;
        }
        if (start < line.Length) yield return (line[start..], 0);
        if (line.Length == 0) yield return (" ", 0);
    }
}
