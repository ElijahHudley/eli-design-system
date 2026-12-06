// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// Open while a view is loaded, visible and its window is not stopped (maui/05b, VisibilityGate).
/// Clocks, timers and caret blinks run only while it is open, so a hidden page never keeps ticking.
/// </summary>
sealed class VisibilityGate
{
    readonly VisualElement _view;
    readonly Action<bool> _changed;
    Window? _window;
    bool _loaded, _stopped, _open;

    public VisibilityGate(VisualElement view, Action<bool> changed)
    {
        _view = view;
        _changed = changed;
        view.Loaded += (_, _) =>
        {
            _loaded = true;
            Watch(view.Window);
            Update();
        };
        view.Unloaded += (_, _) =>
        {
            _loaded = false;
            Watch(null);
            Update();
        };
        view.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(VisualElement.IsVisible)) Update();
            else if (e.PropertyName == nameof(VisualElement.Window))
            {
                Watch(_loaded ? view.Window : null);
                Update();
            }
        };
        _loaded = view.IsLoaded;
        if (_loaded) Watch(view.Window);
    }

    public bool IsOpen => _open;

    void Watch(Window? window)
    {
        if (_window == window) return;
        if (_window is not null)
        {
            _window.Stopped -= OnStopped;
            _window.Resumed -= OnResumed;
        }
        _window = window;
        _stopped = false;
        if (_window is not null)
        {
            _window.Stopped += OnStopped;
            _window.Resumed += OnResumed;
        }
    }

    void OnStopped(object? sender, EventArgs e)
    {
        _stopped = true;
        Update();
    }

    void OnResumed(object? sender, EventArgs e)
    {
        _stopped = false;
        Update();
    }

    /// <summary>Re-evaluates; call after something the owner tracks changes.</summary>
    public void Update()
    {
        var open = _loaded && _view.IsVisible && !_stopped;
        if (open == _open) return;
        _open = open;
        _changed(open);
    }
}
