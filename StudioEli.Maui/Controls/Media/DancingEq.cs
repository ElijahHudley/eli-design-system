// Depends on: Controls/Kit.cs, Controls/Display/Progress.cs (Spinner).
namespace StudioEli;

/// <summary>
/// DancingEq marks the playing track (extremo C-11): the Spinner's three bars, 2 wide and 12 tall, at 0.9, 0.8 and
/// 1.1 s. Decorative: hidden from assistive technology (the row says "Playing"), still when paused, under reduced
/// motion and while the window is hidden.
/// </summary>
public class DancingEq : Spinner
{
    public static readonly BindableProperty IsPlayingProperty = BindableProperty.Create(
        nameof(IsPlaying), typeof(bool), typeof(DancingEq), false, propertyChanged: (b, _, n) => ((DancingEq)b).IsRunning = (bool)n);

    public bool IsPlaying { get => (bool)GetValue(IsPlayingProperty); set => SetValue(IsPlayingProperty, value); }

    public DancingEq() : base(decorative: true)
    {
        IsRunning = false;
        WidthRequest = Tokens.Measure.EqBar * 5;
        HeightRequest = 12;
    }
}
