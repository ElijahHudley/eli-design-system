// Depends on: Controls/Inputs/VisibilityGate.cs
namespace StudioEli;

/// <summary>
/// A one-shot dispatcher timer that re-arms itself (maui/05b): each tick asks for the delay to the next one,
/// so a clock lands on second boundaries instead of drifting. Runs only while the VisibilityGate is open and
/// <see cref="IsEnabled"/> is true.
/// </summary>
sealed class Ticker
{
    readonly VisualElement _view;
    readonly Func<TimeSpan> _delay;
    readonly Action _tick;
    readonly VisibilityGate _gate;
    IDispatcherTimer? _timer;
    bool _enabled = true;

    public Ticker(VisualElement view, Func<TimeSpan> delay, Action tick)
    {
        _view = view;
        _delay = delay;
        _tick = tick;
        _gate = new VisibilityGate(view, _ => Update());
    }

    /// <summary>False pauses the ticks, for example while a countdown is stopped.</summary>
    public bool IsEnabled
    {
        get => _enabled;
        set
        {
            if (_enabled == value) return;
            _enabled = value;
            Update();
        }
    }

    /// <summary>True while ticks are scheduled.</summary>
    public bool IsRunning => _timer?.IsRunning == true;

    /// <summary>Stops and starts again, for a delay rule that changed.</summary>
    public void Restart()
    {
        _timer?.Stop();
        Update();
    }

    void Update()
    {
        var run = _enabled && _gate.IsOpen;
        if (!run)
        {
            _timer?.Stop();
            return;
        }
        if (_timer is null)
        {
            if (_view.Dispatcher is not { } dispatcher) return;
            _timer = dispatcher.CreateTimer();
            _timer.IsRepeating = false;
            _timer.Tick += (_, _) =>
            {
                _tick();
                Schedule();
            };
        }
        // Coming back from hidden: catch up at once, then return to the boundary schedule.
        _tick();
        Schedule();
    }

    void Schedule()
    {
        if (_timer is null || !_enabled || !_gate.IsOpen) return;
        var delay = _delay();
        _timer.Interval = delay < TimeSpan.FromMilliseconds(10) ? TimeSpan.FromMilliseconds(10) : delay;
        _timer.Start();
    }

    /// <summary>Time until the next whole second of <paramref name="now"/>, plus a small margin past the boundary.</summary>
    public static TimeSpan ToNextSecond(DateTimeOffset now) =>
        TimeSpan.FromMilliseconds(1000 - now.Millisecond + 5);

    /// <summary>Time until the next whole minute.</summary>
    public static TimeSpan ToNextMinute(DateTimeOffset now) =>
        TimeSpan.FromMilliseconds((60 - now.Second) * 1000 - now.Millisecond + 5);
}
