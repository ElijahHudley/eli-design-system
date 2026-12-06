// Depends on: Controls/Kit.cs.
namespace StudioEli;

/// <summary>
/// Lightbox shows one photograph at a time over the whole page (P09): the image fitted on stage, a top strip with the
/// position code (03 / 12), the caption and a close square, and previous and next squares at the sides. Swipe left or
/// right to move. Fades in over dur-3. Place it last in the page's root grid, like BottomSheet.
/// </summary>
public class Lightbox : ThemedView
{
    public static readonly BindableProperty IsOpenProperty = Prop<Lightbox, bool>(nameof(IsOpen), false, BindingMode.TwoWay,
        changed: (l, _, n) => l.Animate(n));
    public static readonly BindableProperty SourcesProperty = Prop<Lightbox, IList<ImageSource>?>(nameof(Sources), null);
    public static readonly BindableProperty CaptionsProperty = Prop<Lightbox, IList<string>?>(nameof(Captions), null);
    public static readonly BindableProperty PositionProperty = Prop<Lightbox, int>(nameof(Position), 0, BindingMode.TwoWay,
        changed: (l, _, n) => l.PositionChanged?.Invoke(l, n));

    public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public IList<ImageSource>? Sources { get => (IList<ImageSource>?)GetValue(SourcesProperty); set => SetValue(SourcesProperty, value); }
    /// <summary>One caption per source: W-021 · DSCF4121 · 1/250 F2.8.</summary>
    public IList<string>? Captions { get => (IList<string>?)GetValue(CaptionsProperty); set => SetValue(CaptionsProperty, value); }
    public int Position { get => (int)GetValue(PositionProperty); set => SetValue(PositionProperty, value); }

    public event EventHandler<int>? PositionChanged;
    public event EventHandler? Closed;

    /// <summary>Opens at an index.</summary>
    public void Show(int index)
    {
        Position = index;
        IsOpen = true;
    }

    readonly Image _image = new() { Aspect = Aspect.AspectFit };
    readonly TextBlock _code = new(Tokens.Text.Label) { VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _caption = new(Tokens.Text.Meta, Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    readonly Cell _prev, _next;
    readonly Grid _root;

    public Lightbox()
    {
        IsVisible = false;
        _prev = DisplayParts.IconSquare(IconKind.Chevl, 44, "Previous photo", () => Move(-1));
        _next = DisplayParts.IconSquare(IconKind.Chevl, 44, "Next photo", () => Move(1), rotation: 180);
        _prev.HorizontalOptions = LayoutOptions.Start;
        _next.HorizontalOptions = LayoutOptions.End;
        _prev.Margin = _next.Margin = Tokens.Space.S12;
        var close = DisplayParts.IconSquare(IconKind.Close, 32, "Close", () => IsOpen = false);

        var strip = new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
            ColumnSpacing = Tokens.Space.S16,
            Padding = new Thickness(Tokens.Space.S16, Tokens.Space.S8),
        };
        strip.Add(_code, 0);
        strip.Add(_caption, 1);
        strip.Add(close, 2);

        var stage = new Grid { Children = { _image, _prev, _next } };
        var left = new SwipeGestureRecognizer { Direction = SwipeDirection.Left };
        left.Swiped += (_, _) => Move(FlowDirection == FlowDirection.RightToLeft ? -1 : 1);
        var right = new SwipeGestureRecognizer { Direction = SwipeDirection.Right };
        right.Swiped += (_, _) => Move(FlowDirection == FlowDirection.RightToLeft ? 1 : -1);
        stage.GestureRecognizers.Add(left);
        stage.GestureRecognizers.Add(right);

        _root = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star)] };
        _root.Add(new Box(Tokens.Key.Stage), 0, 0);
        Grid.SetRowSpan(_root.Children[0] as View, 3);
        _root.Add(strip, 0, 0);
        _root.Add(Box.HRule(), 0, 1);
        _root.Add(stage, 0, 2);
        Content = _root;
        Ready();
    }

    /// <summary>Sources, or captions alone while images load.</summary>
    int Count => Math.Max(Sources?.Count ?? 0, Captions?.Count ?? 0);

    void Move(int by)
    {
        if (Count == 0) return;
        Position = Math.Clamp(Position + by, 0, Count - 1);
    }

    void Animate(bool open)
    {
        if (open)
        {
            IsVisible = true;
            Opacity = 0;
            Motion.Run(this, "se-lightbox", 0, 1, Tokens.Dur.D3, Tokens.Ease.Out, v => Opacity = v, keepUnderReducedMotion: true);
        }
        else
        {
            Motion.Run(this, "se-lightbox", Opacity, 0, Tokens.Dur.D3, Easing.Linear, v => Opacity = v, keepUnderReducedMotion: true, finished: () =>
            {
                IsVisible = false;
                Closed?.Invoke(this, EventArgs.Empty);
            });
        }
    }

    protected override void Restyle()
    {
        var count = Count;
        var i = Math.Clamp(Position, 0, Math.Max(0, count - 1));
        _image.Source = Sources is { } s && i < s.Count ? s[i] : null;
        _code.Text = count > 0 ? $"{i + 1:00} / {count:00}" : "";
        var caption = Captions is { } c && i < c.Count ? c[i] : null;
        _caption.Text = caption;
        _prev.IsEnabled = i > 0;
        _next.IsEnabled = i < count - 1;
        SemanticProperties.SetDescription(_image, caption ?? $"Photo {i + 1} of {count}");
        SemanticProperties.SetDescription(_code, $"Photo {i + 1} of {count}");
    }
}
