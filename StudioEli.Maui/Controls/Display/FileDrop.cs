// Depends on: Controls/Kit.cs.
namespace StudioEli;

/// <summary>
/// FileDrop takes files dragged onto it (K36): a dashed 1 px rule frame with a title, a count or limit line and a
/// browse action. While something is dragged over, the frame fills accent-mid and the rule turns accent.
/// The consumer reads the dropped data and opens its own picker from BrowseClicked.
/// </summary>
public class FileDrop : ThemedView
{
    public static readonly BindableProperty TitleProperty = Prop<FileDrop, string?>(nameof(Title), null);
    public static readonly BindableProperty MetaProperty = Prop<FileDrop, string?>(nameof(Meta), null);
    public static readonly BindableProperty BrowseTextProperty = Prop<FileDrop, string?>(nameof(BrowseText), "Browse");

    /// <summary>DROP RAW FILES.</summary>
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>The limits: CR3 · ARW · JPG · UP TO 2 GB.</summary>
    public string? Meta { get => (string?)GetValue(MetaProperty); set => SetValue(MetaProperty, value); }
    public string? BrowseText { get => (string?)GetValue(BrowseTextProperty); set => SetValue(BrowseTextProperty, value); }

    /// <summary>Something was dropped. Read it from the event's Data, or PlatformArgs for native file items.</summary>
    public event EventHandler<DropEventArgs>? Dropped;
    public event EventHandler? BrowseClicked;

    public bool IsDragOver { get; private set; }

    readonly Panel _frame = new() { StrokeDashArray = [4, 3], Padding = Tokens.Space.S24, MinimumHeightRequest = 120 };
    readonly TextBlock _title = new(Tokens.Text.Section) { HorizontalTextAlignment = TextAlignment.Center, HorizontalOptions = LayoutOptions.Center };
    readonly TextBlock _meta = new(Tokens.Text.Meta, Tokens.Key.InkMuted) { HorizontalTextAlignment = TextAlignment.Center, HorizontalOptions = LayoutOptions.Center };
    readonly TextBlock _browse = new(Tokens.Text.Label);
    readonly Cell _browseCell;
    readonly Icon _icon = new(IconKind.Download, Tokens.Sizes.IconL, Tokens.Key.InkMuted) { HorizontalOptions = LayoutOptions.Center, Rotation = 180 };

    public FileDrop()
    {
        _browseCell = DisplayParts.TextAction(_browse, () => BrowseClicked?.Invoke(this, EventArgs.Empty));
        _browseCell.HorizontalOptions = LayoutOptions.Center;
        _frame.Content = new VerticalStackLayout
        {
            Spacing = Tokens.Space.S8,
            VerticalOptions = LayoutOptions.Center,
            Children = { _icon, _title, _meta, _browseCell },
        };
        var drop = new DropGestureRecognizer { AllowDrop = true };
        drop.DragOver += (_, e) =>
        {
            e.AcceptedOperation = DataPackageOperation.Copy;
            SetDragOver(true);
        };
        drop.DragLeave += (_, _) => SetDragOver(false);
        drop.Drop += (_, e) =>
        {
            SetDragOver(false);
            Dropped?.Invoke(this, e);
        };
        _frame.GestureRecognizers.Add(drop);
        Content = _frame;
        Ready();
    }

    void SetDragOver(bool over)
    {
        if (IsDragOver == over) return;
        IsDragOver = over;
        Restyle();
    }

    protected override void Restyle()
    {
        _frame.StrokeInk = IsDragOver ? Tokens.Key.Accent : Tokens.Key.Rule;
        _frame.FillInk = IsDragOver ? Tokens.Key.AccentMid : null;
        _icon.Ink = IsDragOver ? Tokens.Key.AccentText : Tokens.Key.InkMuted;
        _title.Text = Title;
        _meta.Text = Meta;
        _meta.IsVisible = !string.IsNullOrEmpty(Meta);
        _browse.Text = BrowseText;
        _browseCell.IsVisible = !string.IsNullOrEmpty(BrowseText);
        SemanticProperties.SetDescription(_browseCell, BrowseText ?? "");
        SemanticProperties.SetDescription(_frame, string.Join(", ", new[] { Title, Meta }.Where(s => !string.IsNullOrEmpty(s))));
    }
}
