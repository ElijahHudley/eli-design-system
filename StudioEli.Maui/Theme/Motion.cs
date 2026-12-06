namespace StudioEli;

/// <summary>Motion rules shared by every control: reduced motion and the Extremo speed factor.</summary>
public static class Motion
{
    static double _speed = 1;

    /// <summary>Extremo speed factor: 0.5, 1, 1.5 or 2. Durations are multiplied by it.</summary>
    public static double Speed
    {
        get => _speed;
        set => _speed = value is 0.5 or 1 or 1.5 or 2 ? value : 1;
    }

    /// <summary>Set to force reduced motion on or off; null follows the system setting.</summary>
    public static bool? ReducedOverride { get; set; }

    public static bool Reduced => ReducedOverride ?? SystemReduced();

    static bool SystemReduced()
    {
#if IOS || MACCATALYST
        return UIKit.UIAccessibility.IsReduceMotionEnabled;
#elif ANDROID
        var resolver = Android.App.Application.Context.ContentResolver;
        return Android.Provider.Settings.Global.GetFloat(resolver, Android.Provider.Settings.Global.AnimatorDurationScale, 1f) == 0f;
#elif WINDOWS
        return !new Windows.UI.ViewManagement.UISettings().AnimationsEnabled;
#else
        return false;
#endif
    }

    /// <summary>A token duration as it should run now.</summary>
    public static uint Ms(int tokenMs, bool extremo = false) =>
        (uint)Math.Max(1, Math.Round(tokenMs * (extremo ? Speed : 1)));

    /// <summary>Runs a value animation. Under reduced motion it jumps to the end unless a fade is allowed.</summary>
    public static void Run(VisualElement owner, string name, double from, double to, int tokenMs, Easing easing,
        Action<double> apply, bool extremo = false, bool keepUnderReducedMotion = false, Action? finished = null)
    {
        owner.AbortAnimation(name);
        if (from == to || (Reduced && !keepUnderReducedMotion) || owner.Handler is null)
        {
            apply(to);
            finished?.Invoke();
            return;
        }
        new Animation(apply, from, to, easing).Commit(owner, name, 16, Ms(tokenMs, extremo),
            finished: (_, cancelled) => { if (!cancelled) finished?.Invoke(); });
    }
}

/// <summary>CSS cubic-bezier timing functions as MAUI easings.</summary>
public static class Bezier
{
    public static Easing Easing(double x1, double y1, double x2, double y2) => new(x =>
    {
        if (x <= 0) return 0;
        if (x >= 1) return 1;
        double lo = 0, hi = 1, t = x;
        for (var i = 0; i < 24; i++)
        {
            var cx = Axis(t, x1, x2);
            if (Math.Abs(cx - x) < 1e-5) break;
            if (cx < x) lo = t; else hi = t;
            t = (lo + hi) / 2;
        }
        return Axis(t, y1, y2);
    });

    static double Axis(double t, double a, double b)
    {
        var u = 1 - t;
        return 3 * u * u * t * a + 3 * u * t * t * b + t * t * t;
    }
}
