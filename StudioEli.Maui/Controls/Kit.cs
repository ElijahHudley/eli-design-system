// Depends on: nothing beyond the foundation.

namespace StudioEli;

/// <summary>
/// Drives a continuous drawing or loop. Frames run only while the owner is loaded and visible, its window is
/// not stopped, and motion is allowed. Shimmer, spinners, grid drift, the oscilloscope and marquees use one.
/// </summary>
public sealed class AmbientLoop
{
    readonly VisualElement _owner;
    readonly string _name;
    readonly Action<double> _frame;
    readonly System.Diagnostics.Stopwatch _clock = new();
    Window? _window;
    bool _wanted, _stopped;

    /// <param name="frame">Called about 60 times a second with the seconds the loop has run.</param>
    public AmbientLoop(VisualElement owner, string name, Action<double> frame)
    {
        _owner = owner;
        _name = name;
        _frame = frame;
        owner.Loaded += (_, _) => Attach();
        owner.Unloaded += (_, _) => Detach();
        owner.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(VisualElement.IsVisible)) Sync();
            else if (e.PropertyName == nameof(VisualElement.Window) && owner.IsLoaded) Attach();
        };
    }

    /// <summary>Functional progress (indeterminate, countdown, loop bar) keeps running under reduced motion.</summary>
    public bool KeepsUnderReducedMotion { get; init; }

    /// <summary>Seconds the loop has run, paused while it is stopped.</summary>
    public double Seconds => _clock.Elapsed.TotalSeconds;

    public bool IsRunning => _owner.AnimationIsRunning(_name);

    /// <summary>Whether the owner wants frames. The loop still waits for load, visibility and the motion setting.</summary>
    public bool IsWanted
    {
        get => _wanted;
        set
        {
            _wanted = value;
            Sync();
        }
    }

    /// <summary>Restarts the clock at zero.</summary>
    public void Reset() => _clock.Reset();

    void Attach()
    {
        Detach();
        _window = _owner.Window;
        if (_window is not null)
        {
            _window.Stopped += OnStopped;
            _window.Resumed += OnResumed;
        }
        _stopped = false;
        Sync();
    }

    void Detach()
    {
        if (_window is not null)
        {
            _window.Stopped -= OnStopped;
            _window.Resumed -= OnResumed;
            _window = null;
        }
        Stop();
    }

    void OnStopped(object? sender, EventArgs e)
    {
        _stopped = true;
        Sync();
    }

    void OnResumed(object? sender, EventArgs e)
    {
        _stopped = false;
        Sync();
    }

    /// <summary>Starts or stops frames to match the current conditions. Call after Motion.ReducedOverride changes.</summary>
    public void Sync()
    {
        var run = _wanted && !_stopped && _owner.Handler is not null && _owner.IsVisible
                  && (KeepsUnderReducedMotion || !Motion.Reduced);
        if (run && !IsRunning)
        {
            _clock.Start();
            new Animation(_ => _frame(Seconds), 0, 1).Commit(_owner, _name, 16, 1000, Easing.Linear, repeat: () => true);
        }
        else if (!run) Stop();
    }

    void Stop()
    {
        if (IsRunning) _owner.AbortAnimation(_name);
        _clock.Stop();
    }
}

/// <summary>Small shared parts for the display, pattern and media controls. Not part of the public surface.</summary>
static class DisplayParts
{
    /// <summary>A square icon button: 1 px rule frame and an ink-muted glyph. The label is its accessible name.</summary>
    public static Cell IconSquare(IconKind kind, double size, string label, Action clicked, double rotation = 0, bool framed = true)
    {
        var icon = new Icon(kind, size >= 40 ? Tokens.Sizes.IconL : size >= 30 ? Tokens.Sizes.IconM : Tokens.Sizes.IconS, Tokens.Key.InkMuted)
        {
            Rotation = rotation,
        };
        var frame = new Panel
        {
            WidthRequest = size,
            HeightRequest = size,
            Content = icon,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
        };
        var cell = new Cell(frame, c =>
        {
            var hovered = c.IsEnabled && c.Hovered;
            icon.Ink = !c.IsEnabled ? Tokens.Key.InkFaint : hovered ? Tokens.Key.Ink : Tokens.Key.InkMuted;
            frame.StrokeInk = framed ? Tokens.Key.Rule : null;
            frame.FillInk = hovered ? Tokens.Key.Surface : null;
        })
        {
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Center,
        };
        cell.Interaction = c => c.Press(frame, icon: true);
        cell.Clicked += (_, _) => clicked();
        SemanticProperties.SetDescription(cell, label);
        if (Platform.IsTouch) cell.MinimumWidthRequest = cell.MinimumHeightRequest = Tokens.Sizes.Touch;
        return cell;
    }

    /// <summary>A text action: a tracked UPPERCASE verb in accent-text, padded to the touch target on touch.</summary>
    public static Cell TextAction(TextBlock label, Action clicked)
    {
        var cell = new Cell(label, c => label.Ink = c.IsEnabled ? Tokens.Key.AccentText : Tokens.Key.InkFaint)
        {
            VerticalOptions = LayoutOptions.Center,
        };
        cell.Interaction = c => c.Press(label);
        cell.Clicked += (_, _) => clicked();
        if (Platform.IsTouch) cell.MinimumHeightRequest = Tokens.Sizes.Touch;
        return cell;
    }

    /// <summary>Hides a decorative view and its children from assistive technology.</summary>
    public static T Decorative<T>(T view) where T : VisualElement
    {
        AutomationProperties.SetIsInAccessibleTree(view, false);
        AutomationProperties.SetExcludedWithChildren(view, true);
        return view;
    }

    /// <summary>A filled square marker: status keys, live dots, the accent mark. Squares stand in for the bullet glyphs Plex lacks.</summary>
    public static Box Square(string ink, double size = 8) => Decorative(new Box(ink)
    {
        WidthRequest = size,
        HeightRequest = size,
        VerticalOptions = LayoutOptions.Center,
        HorizontalOptions = LayoutOptions.Start,
    });

    /// <summary>m:ss, or h:mm:ss past an hour. Timecodes keep their digits in order in every direction.</summary>
    public static string Time(TimeSpan t)
    {
        if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{(int)t.TotalMinutes}:{t.Seconds:00}";
    }

    /// <summary>Spoken time: 1 minute 36 seconds.</summary>
    public static string SpokenTime(TimeSpan t) =>
        t.TotalHours >= 1 ? $"{(int)t.TotalHours} hours {t.Minutes} minutes" : $"{(int)t.TotalMinutes} minutes {t.Seconds} seconds";
}

public enum MarkDirection { Up, Down, Start, End }

/// <summary>The shapes the type does not carry (IBM Plex has no ▸ ▲ ▼ ★ ■), drawn on a canvas in square geometry.</summary>
static class DisplayGlyphs
{

    /// <summary>A solid triangle pointing in a direction, fitted to the rectangle.</summary>
    public static void Triangle(ICanvas canvas, RectF r, MarkDirection direction)
    {
        var path = new PathF();
        switch (direction)
        {
            case MarkDirection.Up:
                path.MoveTo(r.Left, r.Bottom); path.LineTo(r.Center.X, r.Top); path.LineTo(r.Right, r.Bottom);
                break;
            case MarkDirection.Down:
                path.MoveTo(r.Left, r.Top); path.LineTo(r.Right, r.Top); path.LineTo(r.Center.X, r.Bottom);
                break;
            case MarkDirection.Start:
                path.MoveTo(r.Right, r.Top); path.LineTo(r.Right, r.Bottom); path.LineTo(r.Left, r.Center.Y);
                break;
            default:
                path.MoveTo(r.Left, r.Top); path.LineTo(r.Right, r.Center.Y); path.LineTo(r.Left, r.Bottom);
                break;
        }
        path.Close();
        canvas.FillPath(path);
    }

    /// <summary>A five-point star. Filled for a set star, a 1 px outline for an empty one.</summary>
    public static void Star(ICanvas canvas, float cx, float cy, float radius, bool filled)
    {
        var path = new PathF();
        for (var i = 0; i < 10; i++)
        {
            var r = i % 2 == 0 ? radius : radius * .45f;
            var a = -MathF.PI / 2 + i * MathF.PI / 5;
            var x = cx + r * MathF.Cos(a);
            var y = cy + r * MathF.Sin(a);
            if (i == 0) path.MoveTo(x, y); else path.LineTo(x, y);
        }
        path.Close();
        canvas.StrokeLineJoin = LineJoin.Miter;
        if (filled) canvas.FillPath(path);
        else
        {
            canvas.StrokeSize = 1;
            canvas.DrawPath(path);
        }
    }
}

/// <summary>A drawn triangle that sits in a text row: sort direction, disclosure state, the play mark in a loop chip.</summary>
public sealed class TriangleMark : Canvas
{
    public static readonly BindableProperty DirectionProperty = BindableProperty.Create(
        nameof(Direction), typeof(MarkDirection), typeof(TriangleMark), MarkDirection.End, propertyChanged: (b, _, _) => ((TriangleMark)b).Invalidate());
    public static readonly BindableProperty InkProperty = BindableProperty.Create(
        nameof(Ink), typeof(string), typeof(TriangleMark), Tokens.Key.InkMuted, propertyChanged: (b, _, _) => ((TriangleMark)b).Invalidate());

    /// <summary>Start and end follow the reading direction.</summary>
    public MarkDirection Direction { get => (MarkDirection)GetValue(DirectionProperty); set => SetValue(DirectionProperty, value); }
    public string Ink { get => (string)GetValue(InkProperty); set => SetValue(InkProperty, value); }

    public TriangleMark(double size = 7)
    {
        WidthRequest = HeightRequest = size;
        VerticalOptions = LayoutOptions.Center;
        HorizontalOptions = LayoutOptions.Center;
        DisplayParts.Decorative(this);
        Paint = (canvas, rect, p) =>
        {
            canvas.FillColor = p[Ink];
            var dir = Direction;
            if (FlowDirection == FlowDirection.RightToLeft && dir is MarkDirection.Start or MarkDirection.End)
                dir = dir == MarkDirection.Start ? MarkDirection.End : MarkDirection.Start;
            DisplayGlyphs.Triangle(canvas, rect.Inflate(-.5f, -.5f), dir);
        };
    }
}

/// <summary>
/// A grid that reserves width ÷ Ratio of height during measure, so any parent (stack, flex, grid) leaves room for it
/// before the first layout pass. Used in place of the primitive AspectBox, which only sets its height after SizeChanged.
/// </summary>
sealed class RatioBox : Grid
{
    double _ratio = 1;

    public double Ratio
    {
        get => _ratio;
        set
        {
            if (value <= 0 || Math.Abs(value - _ratio) < 1e-6) return;
            _ratio = value;
            InvalidateMeasure();
        }
    }

    public RatioBox() => IsClippedToBounds = true;

    protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
    {
        var width = WidthRequest >= 0 ? WidthRequest : widthConstraint;
        if (!double.IsFinite(width))
        {
            // No width to work from (an unconstrained row): fall back to the height, then to the content.
            if (HeightRequest >= 0) width = HeightRequest * _ratio;
            else if (double.IsFinite(heightConstraint)) width = heightConstraint * _ratio;
            else return base.MeasureOverride(widthConstraint, heightConstraint);
        }
        var height = width / _ratio;
        base.MeasureOverride(width, height);
        return new Size(width, height);
    }
}
