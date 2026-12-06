// Depends on: Controls/Kit.cs, Controls/Motifs/Artwork.cs, Controls/Media/DancingEq.cs, Controls/Display/StarRating.cs (Flag, ColorLabel).
namespace StudioEli;

public enum MediaFit
{
    /// <summary>Public grids: the image fills the tile.</summary>
    Cover,
    /// <summary>Admin library cells: the whole image with 10 px padding.</summary>
    Contain,
}

public enum MediaVariant
{
    /// <summary>A photograph: the image in its aspect ratio, with index, rating, flag and colour label overlays.</summary>
    Photo,
    /// <summary>An album: a 1:1 artwork stack over a title and one meta line.</summary>
    Album,
    /// <summary>A mix: an 84 px artwork beside a title and a two-line reason.</summary>
    Mix,
    /// <summary>A video: a 16:9 artwork with a duration plate and the loop bar, over a title and meta.</summary>
    Video,
    /// <summary>A YouTube result: a 104 px artwork (ghost 72, wedge 30) beside a title, meta and a source plate.</summary>
    Youtube,
}

/// <summary>
/// MediaTile frames one photograph, album, mix, video or YouTube result (K40, extremo C-07). It reserves its aspect
/// ratio and fills with stage while loading. Text never sits on the image: tags, durations and badges have solid
/// plates. Selected tiles take a 2 px accent frame; rejected frames dim.
/// </summary>
public class MediaTile : Pressable
{
    public static readonly BindableProperty VariantProperty = Prop<MediaTile, MediaVariant>(nameof(Variant), MediaVariant.Photo, structure: true);
    public static readonly BindableProperty SourceProperty = Prop<MediaTile, ImageSource?>(nameof(Source), null);
    public static readonly BindableProperty AspectRatioProperty = Prop<MediaTile, double>(nameof(AspectRatio), 4d / 3);
    public static readonly BindableProperty IndexProperty = Prop<MediaTile, string?>(nameof(Index), null);
    public static readonly BindableProperty IsVideoProperty = Prop<MediaTile, bool>(nameof(IsVideo), false);
    public static readonly BindableProperty FitProperty = Prop<MediaTile, MediaFit>(nameof(Fit), MediaFit.Cover);
    public static readonly BindableProperty TitleProperty = Prop<MediaTile, string?>(nameof(Title), null);
    public static readonly BindableProperty MetaProperty = Prop<MediaTile, string?>(nameof(Meta), null);
    public static readonly BindableProperty CodeProperty = Prop<MediaTile, string?>(nameof(Code), null);
    public static readonly BindableProperty NumeralProperty = Prop<MediaTile, string?>(nameof(Numeral), null);
    public static readonly BindableProperty BadgeProperty = Prop<MediaTile, string?>(nameof(Badge), null);
    public static readonly BindableProperty DurationProperty = Prop<MediaTile, string?>(nameof(Duration), null);
    public static readonly BindableProperty IsSelectedProperty = Prop<MediaTile, bool>(nameof(IsSelected), false);
    public static readonly BindableProperty RatingProperty = Prop<MediaTile, int>(nameof(Rating), 0);
    public static readonly BindableProperty FlagProperty = Prop<MediaTile, Flag>(nameof(Flag), Flag.None);
    public static readonly BindableProperty LabelProperty = Prop<MediaTile, ColorLabel>(nameof(Label), ColorLabel.None);
    public static readonly BindableProperty IsLargeProperty = Prop<MediaTile, bool>(nameof(IsLarge), false);

    public MediaVariant Variant { get => (MediaVariant)GetValue(VariantProperty); set => SetValue(VariantProperty, value); }
    public ImageSource? Source { get => (ImageSource?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    /// <summary>Width over height for photos. Albums are 1:1 and videos 16:9 whatever this says.</summary>
    public double AspectRatio { get => (double)GetValue(AspectRatioProperty); set => SetValue(AspectRatioProperty, value); }
    /// <summary>The index tag, top left on a bg plate: C-01.</summary>
    public string? Index { get => (string?)GetValue(IndexProperty); set => SetValue(IndexProperty, value); }
    /// <summary>Shows the 2 px accent loop bar. Video tiles always show it.</summary>
    public bool IsVideo { get => (bool)GetValue(IsVideoProperty); set => SetValue(IsVideoProperty, value); }
    public MediaFit Fit { get => (MediaFit)GetValue(FitProperty); set => SetValue(FitProperty, value); }
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>ARTIST · YEAR, or the two-line reason on a mix.</summary>
    public string? Meta { get => (string?)GetValue(MetaProperty); set => SetValue(MetaProperty, value); }
    /// <summary>The entity code on the artwork. It also picks the tint pair.</summary>
    public string? Code { get => (string?)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    /// <summary>The ghost numeral on the artwork.</summary>
    public string? Numeral { get => (string?)GetValue(NumeralProperty); set => SetValue(NumeralProperty, value); }
    /// <summary>The genre or source plate: AMBIENT, YOUTUBE.</summary>
    public string? Badge { get => (string?)GetValue(BadgeProperty); set => SetValue(BadgeProperty, value); }
    /// <summary>The duration plate on videos: 4:12.</summary>
    public string? Duration { get => (string?)GetValue(DurationProperty); set => SetValue(DurationProperty, value); }
    public bool IsSelected { get => (bool)GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }
    /// <summary>0 hides the rating plate.</summary>
    public int Rating { get => (int)GetValue(RatingProperty); set => SetValue(RatingProperty, value); }
    /// <summary>Rejected photos dim to .4.</summary>
    public Flag Flag { get => (Flag)GetValue(FlagProperty); set => SetValue(FlagProperty, value); }
    public ColorLabel Label { get => (ColorLabel)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>Desktop artwork: ghost 80 and wedge 30 on albums.</summary>
    public bool IsLarge { get => (bool)GetValue(IsLargeProperty); set => SetValue(IsLargeProperty, value); }

    readonly Grid _layout = [];
    readonly RatioBox _box = new();
    readonly Box _stage = new(Tokens.Key.Stage);
    readonly Image _image = new();
    readonly ArtworkStack _artwork = new();
    readonly TextBlock _tag = new(Tokens.Text.Meta.Tracked(.22)) { Margin = new Thickness(Tokens.Space.S8, Tokens.Space.S4) };
    readonly Grid _tagBox;
    readonly LabelSquare _label = new() { Margin = Tokens.Space.S8 };
    readonly FlagBadge _flag = new() { Margin = Tokens.Space.S6, HorizontalOptions = LayoutOptions.End };
    readonly Panel _rating = new() { StrokeThickness = 0, FillInk = Tokens.Key.Bg, Padding = new Thickness(Tokens.Space.S6, Tokens.Space.S2), Margin = Tokens.Space.S6, HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.End };
    readonly TextBlock _ratingText = new(Tokens.Text.ExMeta.Tracked(0));
    readonly Panel _plate = new() { StrokeThickness = 0, FillInk = Tokens.Key.Bg, Padding = new Thickness(Tokens.Space.S6, Tokens.Space.S2), Margin = Tokens.Space.S6, HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.End };
    readonly TextBlock _plateText = new(Tokens.Text.ExMeta.Tracked(.12));
    readonly Box _loop = new(Tokens.Key.Accent) { HeightRequest = Tokens.Stroke.Indicator, VerticalOptions = LayoutOptions.End };
    readonly Panel _selection = new() { StrokeThickness = Tokens.Stroke.Indicator, StrokeInk = Tokens.Key.Accent, InputTransparent = true };
    readonly TextBlock _title = new(Tokens.Text.ExCardTitle.At(14)) { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    readonly TextBlock _meta = new(Tokens.Text.ExMeta, Tokens.Key.InkMuted);
    readonly VerticalStackLayout _text;

    public MediaTile()
    {
        _tagBox = new Grid { HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start, Children = { new Box(Tokens.Key.Bg), _tag } };
        var star = new Canvas((canvas, rect, p) =>
        {
            canvas.FillColor = p.Ink;
            DisplayGlyphs.Star(canvas, rect.Center.X, rect.Center.Y, rect.Width / 2, true);
        }) { WidthRequest = 9, HeightRequest = 9, VerticalOptions = LayoutOptions.Center };
        _rating.Content = new HorizontalStackLayout { Spacing = Tokens.Space.S4, Children = { star, _ratingText } };
        _plate.Content = _plateText;
        var marks = new HorizontalStackLayout { HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start, Children = { _tagBox, _label } };
        foreach (var layer in new View[] { _stage, _image, _artwork, marks, _flag, _rating, _plate, _loop, _selection }) _box.Children.Add(layer);
        AutomationProperties.SetIsInAccessibleTree(_box, false);
        AutomationProperties.SetExcludedWithChildren(_box, true);
        _title.Margin = new Thickness(0, Tokens.Space.S4, 0, Tokens.Space.S2);
        _text = new VerticalStackLayout { Children = { _title, _meta } };
        Content = _layout;
        Ready();
    }

    protected override void Rebuild()
    {
        _layout.Clear();
        _layout.RowDefinitions.Clear();
        _layout.ColumnDefinitions.Clear();
        var side = Variant is MediaVariant.Mix or MediaVariant.Youtube;
        if (side)
        {
            var art = Variant == MediaVariant.Mix ? 84 : 104;
            _layout.ColumnDefinitions = [new(new GridLength(art)), new(GridLength.Star)];
            _layout.ColumnSpacing = Tokens.Space.S12;
            _box.VerticalOptions = LayoutOptions.Start;
            _text.VerticalOptions = LayoutOptions.Center;
            _layout.Add(_box, 0);
            _layout.Add(_text, 1);
        }
        else
        {
            _layout.RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)];
            _layout.ColumnSpacing = 0;
            _box.VerticalOptions = LayoutOptions.Fill;
            _text.VerticalOptions = LayoutOptions.Start;
            _layout.Add(_box, 0, 0);
            _layout.Add(_text, 0, 1);
        }
    }

    protected override void OnInteraction(bool pressChanged, bool hoverChanged) => Feedback(_layout);

    protected override void Restyle()
    {
        var photo = Variant == MediaVariant.Photo;
        var ratio = Variant switch { MediaVariant.Photo => AspectRatio, MediaVariant.Video => 16d / 9, _ => 1d };
        _box.Ratio = ratio;

        _image.IsVisible = photo;
        _image.Source = photo ? Source : null;
        _image.Aspect = Fit == MediaFit.Cover ? Aspect.AspectFill : Aspect.AspectFit;
        _image.Margin = Fit == MediaFit.Cover ? 0 : Tokens.Space.S10;
        _image.Opacity = Flag == Flag.Reject ? .4 : 1;

        _artwork.IsVisible = !photo;
        if (!photo)
        {
            _artwork.AspectRatio = ratio;
            _artwork.Source = Source;
            _artwork.TintId = Code ?? Title;
            _artwork.Code = Variant == MediaVariant.Mix ? null : Code;
            _artwork.Numeral = Numeral;
            var large = Variant == MediaVariant.Youtube || IsLarge;
            _artwork.NumeralSize = Variant switch { MediaVariant.Youtube => 72, MediaVariant.Mix => 48, _ => IsLarge ? 80 : 64 };
            _artwork.WedgeSize = large ? 30 : Tokens.Motif.Wedge;
            _artwork.HasWedge = Variant != MediaVariant.Video;
        }

        _tag.Text = Index;
        _tagBox.IsVisible = !string.IsNullOrEmpty(Index);
        _label.Label = photo ? Label : ColorLabel.None;
        _flag.Flag = photo ? Flag : Flag.None;
        _ratingText.Text = Rating.ToString(System.Globalization.CultureInfo.CurrentCulture);
        _rating.IsVisible = photo && Rating > 0;

        var plate = Variant switch
        {
            MediaVariant.Video => Duration,
            MediaVariant.Album or MediaVariant.Youtube => Badge,
            _ => null,
        };
        _plateText.Text = plate;
        _plate.IsVisible = !string.IsNullOrEmpty(plate);
        _loop.IsVisible = IsVideo || Variant == MediaVariant.Video;
        _selection.IsVisible = IsSelected;

        _title.Text = Title;
        _title.IsVisible = !photo && !string.IsNullOrEmpty(Title);
        _meta.Text = Meta;
        _meta.IsVisible = !photo && !string.IsNullOrEmpty(Meta);
        if (Variant == MediaVariant.Mix)
        {
            _meta.LineBreakMode = LineBreakMode.WordWrap;
            _meta.MaxLines = 2;
        }
        else
        {
            _meta.LineBreakMode = LineBreakMode.TailTruncation;
            _meta.MaxLines = 1;
        }
        _text.IsVisible = _title.IsVisible || _meta.IsVisible;

        var spoken = new List<string?> { Title ?? Index, Meta };
        if (Variant == MediaVariant.Video) spoken.Add(Duration);
        if (photo && Rating > 0) spoken.Add(Rating == 1 ? "1 star" : $"{Rating} stars");
        if (photo && Flag != Flag.None) spoken.Add(Flag == Flag.Pick ? "Picked" : "Rejected");
        if (photo && Label != ColorLabel.None) spoken.Add($"{Label} label");
        SemanticProperties.SetDescription(this, string.Join(", ", spoken.Where(s => !string.IsNullOrEmpty(s))));
        SemanticProperties.SetHint(this, IsSelected ? "Selected" : "");
    }
}

/// <summary>SignalField is the dot-grid ground for empty, error and offline states and for auth backgrounds.</summary>
public class SignalField : ThemedView
{
    public static readonly BindableProperty TitleProperty = Prop<SignalField, string?>(nameof(Title), null);
    public static readonly BindableProperty MetaProperty = Prop<SignalField, string?>(nameof(Meta), null);
    public static readonly BindableProperty ActionProperty = Prop<SignalField, View?>(nameof(Action), null,
        changed: (s, _, n) => s._action.Content = n);
    public static readonly BindableProperty IsFramedProperty = Prop<SignalField, bool>(nameof(IsFramed), true);

    /// <summary>The state title: display type, UPPERCASE.</summary>
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>The one count line. No explanatory paragraph.</summary>
    public string? Meta { get => (string?)GetValue(MetaProperty); set => SetValue(MetaProperty, value); }
    /// <summary>The one action, usually a Button.</summary>
    public View? Action { get => (View?)GetValue(ActionProperty); set => SetValue(ActionProperty, value); }
    public bool IsFramed { get => (bool)GetValue(IsFramedProperty); set => SetValue(IsFramedProperty, value); }

    const float Pitch = 11, Dot = 1.2f;

    readonly Panel _frame = new();
    readonly TextBlock _title = new(Tokens.Text.DisplayCard.At(30));
    readonly TextBlock _meta = new(Tokens.Text.Label, Tokens.Key.InkMuted);
    readonly ContentView _action = new() { HorizontalOptions = LayoutOptions.Start };

    public SignalField()
    {
        _title.Wrapping();
        var dots = new Canvas((canvas, rect, p) =>
        {
            canvas.FillColor = p.Bg;
            canvas.FillRectangle(rect);
            canvas.FillColor = p.Dot;
            for (var y = rect.Top + Pitch / 2; y < rect.Bottom; y += Pitch)
                for (var x = rect.Left + Pitch / 2; x < rect.Right; x += Pitch)
                    canvas.FillCircle(x, y, Dot);
        });
        AutomationProperties.SetIsInAccessibleTree(dots, false);
        var stack = new VerticalStackLayout
        {
            Spacing = Tokens.Space.S12,
            Padding = Tokens.Space.S12,
            VerticalOptions = LayoutOptions.End,
            Children = { _title, _meta, _action },
        };
        _frame.Content = new Grid { Children = { dots, stack } };
        Content = _frame;
        Ready();
    }

    protected override void Restyle()
    {
        _frame.StrokeThickness = IsFramed ? Tokens.Stroke.Hairline : 0;
        _title.Text = Title;
        _title.IsVisible = !string.IsNullOrEmpty(Title);
        _meta.Text = Meta;
        _meta.IsVisible = !string.IsNullOrEmpty(Meta);
        _action.IsVisible = Action is not null;
    }
}

/// <summary>AlbumTile shows an album, mix or video as a 1:1 artwork stack with a title and one meta line (C-07, M-02).</summary>
public class AlbumTile : Pressable
{
    public static readonly BindableProperty SourceProperty = Prop<AlbumTile, ImageSource?>(nameof(Source), null);
    public static readonly BindableProperty TitleProperty = Prop<AlbumTile, string>(nameof(Title), "");
    public static readonly BindableProperty MetaProperty = Prop<AlbumTile, string?>(nameof(Meta), null);
    public static readonly BindableProperty CodeProperty = Prop<AlbumTile, string?>(nameof(Code), null);
    public static readonly BindableProperty NumeralProperty = Prop<AlbumTile, string?>(nameof(Numeral), null);
    public static readonly BindableProperty BadgeProperty = Prop<AlbumTile, string?>(nameof(Badge), null);
    public static readonly BindableProperty HasWedgeProperty = Prop<AlbumTile, bool>(nameof(HasWedge), true);

    /// <summary>The cover art. Without it the tint stands alone.</summary>
    public ImageSource? Source { get => (ImageSource?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>ARTIST · YEAR.</summary>
    public string? Meta { get => (string?)GetValue(MetaProperty); set => SetValue(MetaProperty, value); }
    /// <summary>The entity code, A-001. It also picks the tint pair.</summary>
    public string? Code { get => (string?)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    /// <summary>The ghost numeral.</summary>
    public string? Numeral { get => (string?)GetValue(NumeralProperty); set => SetValue(NumeralProperty, value); }
    /// <summary>The genre badge.</summary>
    public string? Badge { get => (string?)GetValue(BadgeProperty); set => SetValue(BadgeProperty, value); }
    /// <summary>The hot corner wedge.</summary>
    public bool HasWedge { get => (bool)GetValue(HasWedgeProperty); set => SetValue(HasWedgeProperty, value); }

    readonly ArtworkStack _artwork = new();
    readonly Grid _art;
    readonly Box _badgePlate = new(Tokens.Key.Bg);
    readonly TextBlock _badge = new(Tokens.Text.ExMeta) { Margin = new Thickness(Tokens.Space.S6, Tokens.Space.S2) };
    readonly Grid _badgeBox;
    readonly TextBlock _title = new(Tokens.Text.ExCardTitle.At(14)) { Margin = new Thickness(0, Tokens.Space.S4, 0, Tokens.Space.S2) };
    readonly TextBlock _meta = new(Tokens.Text.ExMeta, Tokens.Key.InkMuted);
    readonly VerticalStackLayout _stack;

    public AlbumTile()
    {
        _badgeBox = new Grid { HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.End, Children = { _badgePlate, _badge } };
        _art = new Grid { Children = { _artwork, _badgeBox } };
        // The art is decoration; the tile is read by title and meta.
        AutomationProperties.SetIsInAccessibleTree(_badgeBox, false);
        _stack = new VerticalStackLayout { Children = { _art, _title, _meta } };
        Content = _stack;
        Ready();
    }

    protected override void OnInteraction(bool pressChanged, bool hoverChanged) => Feedback(_stack);

    protected override void Restyle()
    {
        _artwork.Source = Source;
        _artwork.TintId = Code ?? Title;
        _artwork.Numeral = Numeral;
        _artwork.Code = Code;
        _artwork.HasWedge = HasWedge;
        _badge.Text = Badge;
        _badgeBox.IsVisible = !string.IsNullOrEmpty(Badge);
        _title.Text = Title;
        _meta.Text = Meta;
        _meta.IsVisible = !string.IsNullOrEmpty(Meta);
        SemanticProperties.SetDescription(this, string.IsNullOrEmpty(Meta) ? Title : $"{Title}, {Meta}");
    }
}

/// <summary>The first name of DancingEq, kept so existing pages compile. Use DancingEq.</summary>
public class Equaliser : DancingEq;

/// <summary>TrackRow is a list row for a track (C-06). The row is one hit target; edit and more are their own.</summary>
public class TrackRow : Pressable
{
    public static readonly BindableProperty CodeProperty = Prop<TrackRow, string?>(nameof(Code), null);
    public static readonly BindableProperty SourceProperty = Prop<TrackRow, ImageSource?>(nameof(Source), null);
    public static readonly BindableProperty TitleProperty = Prop<TrackRow, string>(nameof(Title), "");
    public static readonly BindableProperty SubtitleProperty = Prop<TrackRow, string?>(nameof(Subtitle), null);
    public static readonly BindableProperty DurationProperty = Prop<TrackRow, string?>(nameof(Duration), null);
    public static readonly BindableProperty BadgeProperty = Prop<TrackRow, string?>(nameof(Badge), null);
    public static readonly BindableProperty IsCurrentProperty = Prop<TrackRow, bool>(nameof(IsCurrent), false);
    public static readonly BindableProperty IsPlayingProperty = Prop<TrackRow, bool>(nameof(IsPlaying), false);
    public static readonly BindableProperty HasGripProperty = Prop<TrackRow, bool>(nameof(HasGrip), false);
    public static readonly BindableProperty IsCheckableProperty = Prop<TrackRow, bool>(nameof(IsCheckable), false);
    public static readonly BindableProperty IsCheckedProperty = Prop<TrackRow, bool>(nameof(IsChecked), false, BindingMode.TwoWay);
    public static readonly BindableProperty HasEditProperty = Prop<TrackRow, bool>(nameof(HasEdit), false);
    public static readonly BindableProperty HasMoreProperty = Prop<TrackRow, bool>(nameof(HasMore), false);
    public static readonly BindableProperty ArtSizeProperty = Prop<TrackRow, double>(nameof(ArtSize), 38d);

    /// <summary>The entity code, T-101.</summary>
    public string? Code { get => (string?)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    public ImageSource? Source { get => (ImageSource?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Subtitle { get => (string?)GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    public string? Duration { get => (string?)GetValue(DurationProperty); set => SetValue(DurationProperty, value); }
    public string? Badge { get => (string?)GetValue(BadgeProperty); set => SetValue(BadgeProperty, value); }
    /// <summary>The current track: code and title in accent-text, with the equaliser.</summary>
    public bool IsCurrent { get => (bool)GetValue(IsCurrentProperty); set => SetValue(IsCurrentProperty, value); }
    public bool IsPlaying { get => (bool)GetValue(IsPlayingProperty); set => SetValue(IsPlayingProperty, value); }
    public bool HasGrip { get => (bool)GetValue(HasGripProperty); set => SetValue(HasGripProperty, value); }
    public bool IsCheckable { get => (bool)GetValue(IsCheckableProperty); set => SetValue(IsCheckableProperty, value); }
    public bool IsChecked { get => (bool)GetValue(IsCheckedProperty); set => SetValue(IsCheckedProperty, value); }
    public bool HasEdit { get => (bool)GetValue(HasEditProperty); set => SetValue(HasEditProperty, value); }
    public bool HasMore { get => (bool)GetValue(HasMoreProperty); set => SetValue(HasMoreProperty, value); }
    /// <summary>Artwork size, 38 to 52.</summary>
    public double ArtSize { get => (double)GetValue(ArtSizeProperty); set => SetValue(ArtSizeProperty, value); }

    public event EventHandler? EditClicked;
    public event EventHandler? MoreClicked;

    readonly Icon _grip = new(IconKind.Grip, Tokens.Sizes.IconM, Tokens.Key.InkFaint);
    readonly Panel _check = new() { WidthRequest = 14, HeightRequest = 14, VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _code = new(Tokens.Text.ExMeta, Tokens.Key.InkFaint);
    readonly Grid _art = new() { IsClippedToBounds = true, VerticalOptions = LayoutOptions.Center };
    readonly Image _image = new() { Aspect = Aspect.AspectFill };
    readonly BoxView _tint = new();
    readonly TextBlock _title = new(Tokens.Text.ExRowTitle);
    readonly TextBlock _sub = new(Tokens.Text.ExMeta.Tracked(.08), Tokens.Key.InkMuted);
    readonly DancingEq _eq = new();
    readonly TextBlock _duration = new(Tokens.Text.ExRowTitle with { Weight = 400 }, Tokens.Key.InkMuted) { HorizontalTextAlignment = TextAlignment.End };
    readonly TextBlock _badge = new(Tokens.Text.ExMeta, Tokens.Key.InkMuted) { Margin = new Thickness(Tokens.Space.S4, 0) };
    readonly Panel _badgeBox;
    readonly Cell _edit, _more;
    readonly Grid _row;

    public TrackRow()
    {
        _art.Children.Add(new Box(Tokens.Key.Stage));
        _art.Children.Add(_image);
        _art.Children.Add(_tint);
        _badgeBox = new Panel { Content = _badge, HeightRequest = 18, VerticalOptions = LayoutOptions.Center };
        _edit = IconCell(IconKind.Edit, () => EditClicked?.Invoke(this, EventArgs.Empty));
        _more = IconCell(IconKind.More, () => MoreClicked?.Invoke(this, EventArgs.Empty));
        // Codes are decoration and hidden from assistive technology.
        AutomationProperties.SetIsInAccessibleTree(_code, false);
        AutomationProperties.SetIsInAccessibleTree(_grip, false);

        var text = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { _title, _sub } };
        _row = new Grid
        {
            ColumnDefinitions =
            [
                new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star),
                new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto),
            ],
            ColumnSpacing = Tokens.Space.S8,
            Padding = new Thickness(2, 11),
        };
        var column = 0;
        foreach (var view in new View[] { _grip, _check, _code, _art, text, _eq, _duration, _badgeBox, _edit, _more }) _row.Add(view, column++);
        Content = new Grid { Children = { _row, Box.HRule() } };
        TouchTarget();
        Ready();
    }

    Cell IconCell(IconKind kind, Action clicked)
    {
        var icon = new Icon(kind, Tokens.Sizes.IconM, Tokens.Key.InkMuted);
        var cell = new Cell(icon) { WidthRequest = 28, HeightRequest = 28, VerticalOptions = LayoutOptions.Center };
        cell.Interaction = c => c.Press(icon, icon: true);
        cell.Clicked += (_, _) => clicked();
        SemanticProperties.SetDescription(cell, kind.ToString());
        return cell;
    }

    protected override void OnClicked()
    {
        if (IsCheckable) IsChecked = !IsChecked;
    }

    protected override void Restyle()
    {
        var accent = IsCurrent ? Tokens.Key.AccentText : null;
        _grip.IsVisible = HasGrip;
        _check.IsVisible = IsCheckable;
        _check.StrokeInk = IsChecked ? Tokens.Key.Accent : Tokens.Key.Line;
        _check.FillInk = IsChecked ? Tokens.Key.Accent : null;
        _code.Text = Code;
        _code.IsVisible = !string.IsNullOrEmpty(Code);
        _code.WidthRequest = 44;
        _code.Ink = accent ?? Tokens.Key.InkFaint;
        _art.WidthRequest = _art.HeightRequest = ArtSize;
        _image.Source = Source;
        _tint.Background = Theme.ArtworkBrush(Code ?? Title);
        _tint.IsVisible = Source is null;
        _title.Text = Title;
        _title.Ink = accent ?? Tokens.Key.Ink;
        _sub.Text = Subtitle;
        _sub.IsVisible = !string.IsNullOrEmpty(Subtitle);
        _eq.IsVisible = IsCurrent;
        _eq.IsPlaying = IsCurrent && IsPlaying;
        _duration.Text = Duration;
        _duration.IsVisible = !string.IsNullOrEmpty(Duration);
        _duration.WidthRequest = 40;
        _badge.Text = Badge;
        _badgeBox.IsVisible = !string.IsNullOrEmpty(Badge);
        _edit.IsVisible = HasEdit;
        _more.IsVisible = HasMore;
        BackgroundColor = IsHovered ? Palette.Surface : Palette.Surface.WithAlpha(0);

        var spoken = new[] { Title, Subtitle, Duration }.Where(s => !string.IsNullOrEmpty(s));
        SemanticProperties.SetDescription(this, string.Join(", ", spoken));
        SemanticProperties.SetHint(this, IsCurrent ? (IsPlaying ? "Playing" : "Current") : IsCheckable && IsChecked ? "Selected" : "");
    }
}
