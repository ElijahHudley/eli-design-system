// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// RouteBar is the 2 px load bar along the top of a view while a route loads (P10, SOURCE 08): it grows from the start
/// edge over 900 ms ease-out, then fades. Under reduced motion it shows full width and fades over 300 ms.
/// Call Start when navigation begins and Finish when the view is ready.
/// </summary>
public class RouteBar : ThemedView
{
    readonly Box _bar = new(Tokens.Key.Accent) { HeightRequest = Tokens.Stroke.Indicator, AnchorX = 0, Scale = 1 };

    public RouteBar()
    {
        _bar.ScaleX = 0;
        _bar.Opacity = 0;
        Content = _bar;
        VerticalOptions = LayoutOptions.Start;
        InputTransparent = true;
        AutomationProperties.SetIsInAccessibleTree(this, false);
        Ready();
    }

    public bool IsLoading { get; private set; }

    public void Start()
    {
        IsLoading = true;
        this.AbortAnimation("se-route-fade");
        _bar.Opacity = 1;
        if (Motion.Reduced)
        {
            _bar.ScaleX = 1;
            return;
        }
        // Grows to 85 percent and waits there for Finish.
        Motion.Run(this, "se-route", 0, .85, Tokens.Loop.RouteBar, Tokens.Ease.Out, v => _bar.ScaleX = v);
    }

    public void Finish()
    {
        if (!IsLoading) return;
        IsLoading = false;
        Motion.Run(this, "se-route", _bar.ScaleX, 1, Tokens.Dur.D3, Tokens.Ease.Out, v => _bar.ScaleX = v, finished: () =>
            Motion.Run(this, "se-route-fade", 1, 0, Tokens.Dur.D4, Easing.Linear, v => _bar.Opacity = v, keepUnderReducedMotion: true,
                finished: () => _bar.ScaleX = 0));
    }

    protected override void Restyle()
    {
        _bar.AnchorX = FlowDirection == FlowDirection.RightToLeft ? 1 : 0;
    }
}

/// <summary>
/// Beam is the Extremo confirmation sweep (extremo 03 §3): a band 30 percent of the height, transparent to accent at
/// .65 to transparent, rising from the bottom over 700 ms ease-beam. Overlay it on a control and call Fire. Off under
/// reduced motion. Decorative.
/// </summary>
public class Beam : Canvas
{
    double _progress = -1;

    public Beam()
    {
        AutomationProperties.SetIsInAccessibleTree(this, false);
        Paint = (canvas, rect, p) =>
        {
            if (_progress < 0) return;
            var band = rect.Height * .3f;
            var y = rect.Bottom - (float)_progress * (rect.Height + band);
            canvas.ClipRectangle(rect);
            // Three flat steps up to the core and back: the band reads as a beam without a gradient brush.
            var steps = new[] { .2f, .45f, .65f, .45f, .2f };
            var h = band / steps.Length;
            for (var i = 0; i < steps.Length; i++)
            {
                canvas.FillColor = p.Accent.WithAlpha(steps[i]);
                canvas.FillRectangle(rect.Left, y + i * h, rect.Width, h);
            }
        };
    }

    public void Fire()
    {
        if (Motion.Reduced) return;
        Motion.Run(this, "se-beam", 0, 1, Tokens.Dur.Beam, Tokens.Ease.Beam, v =>
        {
            _progress = v;
            Invalidate();
        }, extremo: true, finished: () =>
        {
            _progress = -1;
            Invalidate();
        });
    }
}
