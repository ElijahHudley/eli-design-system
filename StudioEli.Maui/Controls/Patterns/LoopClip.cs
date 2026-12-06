// Depends on: Controls/Kit.cs (RatioBox).
namespace StudioEli;

/// <summary>
/// LoopClip frames a short muted loop (P11): the consumer's own video view (the library ships no player), a poster
/// shown until IsPlaying, an index tag on a bg plate, and the 2 px accent loop bar showing Progress. The poster stays
/// under reduced motion when the consumer pauses the loop; text never sits on the image.
/// </summary>
public class LoopClip : ThemedView
{
    public static readonly BindableProperty VideoProperty = Prop<LoopClip, View?>(nameof(Video), null, structure: true);
    public static readonly BindableProperty PosterProperty = Prop<LoopClip, ImageSource?>(nameof(Poster), null);
    public static readonly BindableProperty IsPlayingProperty = Prop<LoopClip, bool>(nameof(IsPlaying), false);
    public static readonly BindableProperty ProgressProperty = Prop<LoopClip, double>(nameof(Progress), 0d);
    public static readonly BindableProperty IndexProperty = Prop<LoopClip, string?>(nameof(Index), null);
    public static readonly BindableProperty AspectRatioProperty = Prop<LoopClip, double>(nameof(AspectRatio), 16d / 9);
    public static readonly BindableProperty DescriptionProperty = Prop<LoopClip, string?>(nameof(Description), null);

    /// <summary>Any view that plays video. Shown over the poster while IsPlaying.</summary>
    public View? Video { get => (View?)GetValue(VideoProperty); set => SetValue(VideoProperty, value); }
    public ImageSource? Poster { get => (ImageSource?)GetValue(PosterProperty); set => SetValue(PosterProperty, value); }
    public bool IsPlaying { get => (bool)GetValue(IsPlayingProperty); set => SetValue(IsPlayingProperty, value); }
    /// <summary>0 to 1 through the loop, from the consumer's player.</summary>
    public double Progress { get => (double)GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }
    public string? Index { get => (string?)GetValue(IndexProperty); set => SetValue(IndexProperty, value); }
    public double AspectRatio { get => (double)GetValue(AspectRatioProperty); set => SetValue(AspectRatioProperty, value); }
    /// <summary>What the loop shows, for assistive technology.</summary>
    public string? Description { get => (string?)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }

    readonly RatioBox _box = new();
    readonly Image _poster = new() { Aspect = Aspect.AspectFill };
    readonly ContentView _video = new();
    readonly TextBlock _tag = new(Tokens.Text.Meta.Tracked(.22)) { Margin = new Thickness(Tokens.Space.S8, Tokens.Space.S4) };
    readonly Grid _tagBox;
    readonly Canvas _loop = new() { HeightRequest = Tokens.Stroke.Indicator, VerticalOptions = LayoutOptions.End };

    public LoopClip()
    {
        _tagBox = new Grid { HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start, Children = { new Box(Tokens.Key.Bg), _tag } };
        AutomationProperties.SetIsInAccessibleTree(_tagBox, false);
        _loop.Paint = (canvas, rect, p) =>
        {
            var w = rect.Width * (float)Math.Clamp(Progress, 0, 1);
            canvas.FillColor = p.Accent;
            canvas.FillRectangle(FlowDirection == FlowDirection.RightToLeft ? rect.Right - w : rect.Left, rect.Top, Progress <= 0 ? rect.Width : w, rect.Height);
        };
        foreach (var layer in new View[] { new Box(Tokens.Key.Stage), _poster, _video, _tagBox, _loop }) _box.Children.Add(layer);
        _box.IsClippedToBounds = true;
        Content = _box;
        Ready();
    }

    protected override void Rebuild() => _video.Content = Video;

    protected override void Restyle()
    {
        _box.Ratio = AspectRatio;
        _poster.Source = Poster;
        _video.IsVisible = IsPlaying && Video is not null;
        _tag.Text = Index;
        _tagBox.IsVisible = !string.IsNullOrEmpty(Index);
        _loop.Invalidate();
        SemanticProperties.SetDescription(this, Description ?? Index ?? "");
    }
}

/// <summary>
/// VideoHero opens a page with a full-width loop (P11, W01): a LoopClip, then an eyebrow, a display title and one
/// action under it on the page ground. Text never sits on the video.
/// </summary>
public class VideoHero : ThemedView
{
    public static readonly BindableProperty EyebrowProperty = Prop<VideoHero, string?>(nameof(Eyebrow), null);
    public static readonly BindableProperty TitleProperty = Prop<VideoHero, string?>(nameof(Title), null);
    public static readonly BindableProperty ActionProperty = Prop<VideoHero, View?>(nameof(Action), null, structure: true);

    public string? Eyebrow { get => (string?)GetValue(EyebrowProperty); set => SetValue(EyebrowProperty, value); }
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>The one action, usually a Button.</summary>
    public View? Action { get => (View?)GetValue(ActionProperty); set => SetValue(ActionProperty, value); }

    /// <summary>The loop. Set its Video, Poster and IsPlaying.</summary>
    public LoopClip Loop { get; } = new();

    readonly TextBlock _eyebrow = new(Tokens.Text.Eyebrow, Tokens.Key.AccentText);
    readonly TextBlock _title = new(Tokens.Text.DisplayHero);
    readonly ContentView _action = new() { HorizontalOptions = LayoutOptions.Start };

    public VideoHero()
    {
        _title.Wrapping();
        SemanticProperties.SetHeadingLevel(_title, SemanticHeadingLevel.Level1);
        Content = new VerticalStackLayout
        {
            Spacing = Tokens.Space.S16,
            Children = { Loop, new VerticalStackLayout { Spacing = Tokens.Space.S12, Children = { _eyebrow, _title, _action } } },
        };
        Ready();
    }

    protected override void Rebuild()
    {
        _action.Content = Action;
        _action.IsVisible = Action is not null;
    }

    protected override void Restyle()
    {
        _title.Type = Palette.IsExtremo ? Tokens.Text.ExDisplayL : Tokens.Text.DisplayHero;
        _eyebrow.Text = Eyebrow;
        _eyebrow.IsVisible = !string.IsNullOrEmpty(Eyebrow);
        _title.Text = Title;
    }
}
