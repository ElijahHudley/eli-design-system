// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// The horizontal track under Scrubber and VolumeRow (extremo C-03): a 2 px rule line, the accent fill to the value and
/// a 9 px square knob. Tap to jump, drag to move. Not public: the media controls own its semantics.
/// </summary>
sealed class MediaTrack : Canvas
{
    double _value, _dragStart;
    bool _dragging;

    /// <summary>0 to 1.</summary>
    public double Value
    {
        get => _value;
        set
        {
            _value = Math.Clamp(double.IsFinite(value) ? value : 0, 0, 1);
            Invalidate();
        }
    }

    public string FillInk { get; set; } = Tokens.Key.Accent;
    public bool IsDragging => _dragging;

    /// <summary>The user moved the value; the bool is true on release.</summary>
    public event Action<double, bool>? Moved;

    public MediaTrack()
    {
        InputTransparent = false;
        HeightRequest = Platform.IsTouch ? Tokens.Sizes.Touch : 20;
        VerticalOptions = LayoutOptions.Center;
        Paint = (canvas, rect, p) =>
        {
            const float knob = 9;
            var y = rect.Center.Y;
            var left = rect.Left + knob / 2;
            var width = rect.Width - knob;
            var rtl = FlowDirection == FlowDirection.RightToLeft;
            var x = rtl ? left + width * (1 - (float)_value) : left + width * (float)_value;
            canvas.FillColor = p.Rule;
            canvas.FillRectangle(left, y - 1, width, 2);
            canvas.FillColor = IsEnabled ? p[FillInk] : p.InkFaint;
            if (rtl) canvas.FillRectangle(x, y - 1, left + width - x, 2);
            else canvas.FillRectangle(left, y - 1, x - left, 2);
            canvas.FillColor = IsEnabled ? (_dragging ? p.AccentText : p.Ink) : p.InkFaint;
            canvas.FillRectangle(x - knob / 2, y - knob / 2, knob, knob);
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, e) =>
        {
            if (!IsEnabled || e.GetPosition(this) is not { } at || Width <= 0) return;
            Set(FromX(at.X), released: true);
        };
        GestureRecognizers.Add(tap);

        var pan = new PanGestureRecognizer();
        pan.PanUpdated += (_, e) =>
        {
            if (!IsEnabled || Width <= 0) return;
            switch (e.StatusType)
            {
                case GestureStatus.Started:
                    _dragging = true;
                    _dragStart = _value;
                    Invalidate();
                    break;
                case GestureStatus.Running:
                    var delta = e.TotalX / Math.Max(1, Width - 9);
                    Set(_dragStart + (FlowDirection == FlowDirection.RightToLeft ? -delta : delta), released: false);
                    break;
                default:
                    _dragging = false;
                    Set(_value, released: true);
                    break;
            }
        };
        GestureRecognizers.Add(pan);
    }

    double FromX(double x)
    {
        var f = (x - 4.5) / Math.Max(1, Width - 9);
        return FlowDirection == FlowDirection.RightToLeft ? 1 - f : f;
    }

    void Set(double value, bool released)
    {
        Value = value;
        Moved?.Invoke(_value, released);
    }
}
