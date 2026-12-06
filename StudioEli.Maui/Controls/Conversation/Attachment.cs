// Depends on: Controls/Display/Progress.cs, Controls/Inputs/IconButton.cs, Controls/Feedback.cs (StatusChip)
using System.Globalization;
using System.Windows.Input;

namespace StudioEli;

public enum AttachmentVariant
{
    /// <summary>A row: 40 square thumb, name and size, trailing remove.</summary>
    Row,
    /// <summary>A square tile with the name and size under it, for images in a grid.</summary>
    Tile,
}

/// <summary>
/// Attachment is a file or image in a message or the composer (shared/04b): square thumb or type code such as PDF,
/// name truncated in the middle, size as Meta, upload progress, a remove button, and a StatusChip on error.
/// </summary>
public class Attachment : ThemedView
{
    public static readonly BindableProperty FileNameProperty = Prop<Attachment, string>(nameof(FileName), "");
    public static readonly BindableProperty SizeBytesProperty = Prop<Attachment, long?>(nameof(SizeBytes), null);
    public static readonly BindableProperty TypeCodeProperty = Prop<Attachment, string?>(nameof(TypeCode), null);
    public static readonly BindableProperty ThumbnailProperty = Prop<Attachment, ImageSource?>(nameof(Thumbnail), null);
    public static readonly BindableProperty ProgressProperty = Prop<Attachment, double?>(nameof(Progress), null);
    public static readonly BindableProperty ErrorProperty = Prop<Attachment, string?>(nameof(Error), null,
        changed: (a, o, n) => a.Announce((string?)o, (string?)n));
    public static readonly BindableProperty CanRemoveProperty = Prop<Attachment, bool>(nameof(CanRemove), false);
    public static readonly BindableProperty RemoveCommandProperty = Prop<Attachment, ICommand?>(nameof(RemoveCommand), null);
    public static readonly BindableProperty VariantProperty = Prop<Attachment, AttachmentVariant>(nameof(Variant), AttachmentVariant.Row, structure: true);
    public static readonly BindableProperty RemoveDescriptionProperty = Prop<Attachment, string>(nameof(RemoveDescription), "Remove");

    public string FileName { get => (string)GetValue(FileNameProperty); set => SetValue(FileNameProperty, value); }
    public long? SizeBytes { get => (long?)GetValue(SizeBytesProperty); set => SetValue(SizeBytesProperty, value); }
    /// <summary>The code shown without a thumbnail. Defaults to the file extension: PDF.</summary>
    public string? TypeCode { get => (string?)GetValue(TypeCodeProperty); set => SetValue(TypeCodeProperty, value); }
    public ImageSource? Thumbnail { get => (ImageSource?)GetValue(ThumbnailProperty); set => SetValue(ThumbnailProperty, value); }
    /// <summary>Upload progress 0 to 1, or null when not uploading.</summary>
    public double? Progress { get => (double?)GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }
    /// <summary>Short error text for the StatusChip: FAILED, TOO LARGE.</summary>
    public string? Error { get => (string?)GetValue(ErrorProperty); set => SetValue(ErrorProperty, value); }
    public bool CanRemove { get => (bool)GetValue(CanRemoveProperty); set => SetValue(CanRemoveProperty, value); }
    /// <summary>Executed with this Attachment.</summary>
    public ICommand? RemoveCommand { get => (ICommand?)GetValue(RemoveCommandProperty); set => SetValue(RemoveCommandProperty, value); }
    public AttachmentVariant Variant { get => (AttachmentVariant)GetValue(VariantProperty); set => SetValue(VariantProperty, value); }
    /// <summary>The remove button's accessible name; the file name is appended.</summary>
    public string RemoveDescription { get => (string)GetValue(RemoveDescriptionProperty); set => SetValue(RemoveDescriptionProperty, value); }

    public event EventHandler? RemoveClicked;

    const double RowThumb = 40;
    const double TileSize = 120;

    readonly Panel _thumb = new() { StrokeInk = Tokens.Key.Rule, FillInk = Tokens.Key.Surface };
    readonly Image _image = new() { Aspect = Aspect.AspectFill };
    readonly TextBlock _code = new(Tokens.Text.Label, Tokens.Key.InkDim) { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _name = new(Tokens.Text.BodyS, Tokens.Key.Ink) { LineBreakMode = LineBreakMode.MiddleTruncation, MaxLines = 1 };
    readonly TextBlock _size = new(Tokens.Text.Meta, Tokens.Key.InkMuted);
    readonly Progress _progress = new() { Mode = ProgressMode.Determinate };
    readonly StatusChip _error = new() { Status = Status.Error, HorizontalOptions = LayoutOptions.Start };
    readonly IconButton _remove = new(SymbolKind.Close, "Remove") { Size = 28, VerticalOptions = LayoutOptions.Start };
    readonly Panel _frame = new() { StrokeInk = Tokens.Key.Rule };

    public Attachment()
    {
        _thumb.Content = new Grid { IsClippedToBounds = true, Children = { _code, _image } };
        AutomationProperties.SetIsInAccessibleTree(_thumb, false);
        _remove.Clicked += (_, _) =>
        {
            RemoveClicked?.Invoke(this, EventArgs.Empty);
            if (RemoveCommand?.CanExecute(this) == true) RemoveCommand.Execute(this);
        };
        Content = _frame;
        Ready();
    }

    /// <summary>1.2 MB style: binary units, one decimal from KB up.</summary>
    public static string FormatSize(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double size = bytes;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }
        return unit == 0 ? $"{bytes} B" : $"{size.ToString("0.0", CultureInfo.CurrentCulture)} {units[unit]}";
    }

    Grid? _layoutGrid;
    VerticalStackLayout? _info;

    protected override void Rebuild()
    {
        // Detach the shared parts from the previous arrangement before they move.
        _layoutGrid?.Clear();
        _info?.Clear();
        var info = new VerticalStackLayout { Spacing = Tokens.Space.S4, Children = { _name, _size, _progress, _error } };
        _info = info;
        if (Variant == AttachmentVariant.Tile)
        {
            _thumb.WidthRequest = _thumb.HeightRequest = TileSize;
            _frame.WidthRequest = TileSize + 2 * Tokens.Space.S8;
            _frame.Padding = Tokens.Space.S8;
            var grid = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)], RowSpacing = Tokens.Space.S8 };
            grid.Add(_thumb, 0, 0);
            grid.Add(_remove, 0, 0);
            _remove.HorizontalOptions = LayoutOptions.End;
            _remove.Margin = Tokens.Space.S4;
            grid.Add(info, 0, 1);
            _layoutGrid = grid;
            _frame.Content = grid;
        }
        else
        {
            _thumb.WidthRequest = _thumb.HeightRequest = RowThumb;
            _frame.WidthRequest = -1;
            _frame.Padding = new Thickness(Tokens.Space.S8);
            var grid = new Grid
            {
                ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
                ColumnSpacing = Tokens.Space.S12,
            };
            grid.Add(_thumb, 0);
            grid.Add(info, 1);
            grid.Add(_remove, 2);
            _remove.HorizontalOptions = LayoutOptions.Center;
            _remove.Margin = 0;
            info.VerticalOptions = LayoutOptions.Center;
            _layoutGrid = grid;
            _frame.Content = grid;
        }
    }

    string Code
    {
        get
        {
            if (!string.IsNullOrEmpty(TypeCode)) return TypeCode;
            var ext = Path.GetExtension(FileName);
            return ext.Length > 1 ? ext[1..].ToUpperInvariant() : "FILE";
        }
    }

    void Announce(string? oldError, string? newError)
    {
        if (!string.IsNullOrEmpty(newError) && newError != oldError)
            SemanticScreenReader.Default.Announce($"{FileName}, {newError}");
    }

    protected override void Restyle()
    {
        var p = Palette;
        _image.Source = Thumbnail;
        _image.IsVisible = Thumbnail is not null;
        _code.Text = Code;
        _code.Type = p.IsExtremo ? Tokens.Text.ExLabel : Tokens.Text.Label;
        _code.IsVisible = Thumbnail is null;
        _name.Text = FileName;
        _size.Text = SizeBytes is { } bytes ? FormatSize(bytes) : null;
        _size.IsVisible = SizeBytes is not null;
        _size.Type = p.IsExtremo ? Tokens.Text.ExMeta : Tokens.Text.Meta;

        var uploading = Progress is not null && Error is null;
        _progress.IsVisible = uploading;
        if (uploading) _progress.Value = Progress!.Value;
        _error.IsVisible = !string.IsNullOrEmpty(Error);
        _error.Text = Error ?? "";
        _frame.StrokeInk = _error.IsVisible ? Tokens.Key.StatusErrorText : Tokens.Key.Rule;
        _frame.FillInk = Tokens.Key.Bg;
        _remove.IsVisible = CanRemove;
        _remove.Label = $"{RemoveDescription} {FileName}";

        var state = Error ?? (uploading ? $"{Math.Round(Progress!.Value * 100)}%" : null);
        SemanticProperties.SetDescription(_name, string.Join(", ", new[] { FileName, _size.Text, state }.Where(s => !string.IsNullOrEmpty(s))));
    }
}
