// Depends on: Controls/Kit.cs.
namespace StudioEli;

/// <summary>
/// Oscilloscope is the player's level scope (extremo C-11): two sines at 0.018 and 0.041 rad/px drawn as 2 px columns,
/// the front in accent and the rear in ink-faint. The amplitude eases toward
/// playing ? (0.45 + volume × 0.55) × (boost ? 1.5 : 1) × (0.6 + 0.4 × meter) : 0 by 4.5 percent a frame.
/// Decorative and hidden from assistive technology; a still trace under reduced motion and while the window is hidden.
/// </summary>
public class Oscilloscope : Canvas
{
    public static readonly BindableProperty IsPlayingProperty = BindableProperty.Create(nameof(IsPlaying), typeof(bool), typeof(Oscilloscope), false,
        propertyChanged: (b, _, _) => ((Oscilloscope)b).Sync());
    public static readonly BindableProperty VolumeProperty = BindableProperty.Create(nameof(Volume), typeof(double), typeof(Oscilloscope), .7);
    public static readonly BindableProperty IsBoostedProperty = BindableProperty.Create(nameof(IsBoosted), typeof(bool), typeof(Oscilloscope), false);
    public static readonly BindableProperty MeterProperty = BindableProperty.Create(nameof(Meter), typeof(double), typeof(Oscilloscope), .5);

    public bool IsPlaying { get => (bool)GetValue(IsPlayingProperty); set => SetValue(IsPlayingProperty, value); }
    /// <summary>0 to 1.</summary>
    public double Volume { get => (double)GetValue(VolumeProperty); set => SetValue(VolumeProperty, value); }
    public bool IsBoosted { get => (bool)GetValue(IsBoostedProperty); set => SetValue(IsBoostedProperty, value); }
    /// <summary>The player's level meter, 0 to 1. Leave at .5 without one.</summary>
    public double Meter { get => (double)GetValue(MeterProperty); set => SetValue(MeterProperty, value); }

    readonly AmbientLoop _loop;
    double _amp, _phase, _last;

    public Oscilloscope()
    {
        DisplayParts.Decorative(this);
        HeightRequest = 36;
        _loop = new AmbientLoop(this, "se-scope", s =>
        {
            var target = Target();
            _amp += (target - _amp) * .045;
            _phase += (s - _last) * 3;
            _last = s;
            if (!IsPlaying && _amp < .002)
            {
                _amp = 0;
                _loop!.IsWanted = false;
            }
            Invalidate();
        });
        Paint = Draw;
        Loaded += (_, _) => Sync();
    }

    double Target() => IsPlaying ? (.45 + Math.Clamp(Volume, 0, 1) * .55) * (IsBoosted ? 1.5 : 1) * (.6 + .4 * Math.Clamp(Meter, 0, 1)) : 0;

    void Sync()
    {
        _loop.IsWanted = true;
        // Without frames (reduced motion, hidden) the trace holds its target.
        if (!_loop.IsRunning) _amp = Target();
        Invalidate();
    }

    void Draw(ICanvas canvas, RectF rect, Palette p)
    {
        var mid = rect.Center.Y;
        var half = rect.Height / 2;
        canvas.FillColor = p.RuleFaint;
        canvas.FillRectangle(rect.Left, mid - .5f, rect.Width, 1);
        if (_amp <= 0) return;
        var amp = Math.Min(1, _amp / 1.5);
        for (var layer = 0; layer < 2; layer++)
        {
            canvas.FillColor = layer == 0 ? p.InkFaint : p.Accent;
            var shift = layer == 0 ? 1.7 : 0;
            var scale = layer == 0 ? .7 : 1;
            for (var x = 0f; x < rect.Width; x += 3)
            {
                var v = Math.Sin(x * .018 + _phase + shift) * .6 + Math.Sin(x * .041 - _phase * 1.3 + shift) * .4;
                var h = (float)(Math.Abs(v) * amp * scale * half);
                canvas.FillRectangle(rect.Left + x, mid - h, 2, Math.Max(1, h * 2));
            }
        }
    }
}
