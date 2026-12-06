// Depends on: Controls/Inputs/Symbol.cs, Controls/Inputs/KeyInput.cs
namespace StudioEli;

/// <summary>The unavailable-day strike shared by Calendar and DateStrip: one 1 px diagonal in ink-faint.</summary>
sealed class StrikeMark : Canvas
{
    public StrikeMark()
    {
        IsVisible = false;
        AutomationProperties.SetIsInAccessibleTree(this, false);
        Paint = (canvas, rect, p) =>
        {
            canvas.StrokeColor = p.InkFaint;
            canvas.StrokeSize = (float)Tokens.Stroke.Hairline;
            canvas.StrokeLineCap = LineCap.Square;
            canvas.DrawLine(rect.Left + 3, rect.Bottom - 3, rect.Right - 3, rect.Top + 3);
        };
    }
}

/// <summary>A square previous / next or trigger button: rule border, muted mark, accent-text on hover.</summary>
sealed class SquareButton : Pressable
{
    readonly Panel _frame = new() { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    readonly Symbol _mark;
    readonly FocusRing _ring = new();
    double _size = 32;
    bool _framed = true;

    public SquareButton(SymbolKind kind, string name, Action onClick)
    {
        _mark = new Symbol(kind, 12, Tokens.Key.InkMuted);
        _frame.Content = _mark;
        Content = new Grid { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, Children = { _frame, _ring } };
        Clicked += (_, _) => onClick();
        SemanticProperties.SetDescription(this, name);
        TouchTarget(width: true);
        KeyInput.AttachActivation(this, _ring);
        Ready();
    }

    /// <summary>Visible side of the square.</summary>
    public double Side
    {
        get => _size;
        set
        {
            _size = value;
            Refresh();
        }
    }

    /// <summary>False for a borderless cell inside a field frame.</summary>
    public bool IsFramed
    {
        get => _framed;
        set
        {
            _framed = value;
            Refresh();
        }
    }

    public SymbolKind Kind
    {
        get => _mark.Kind;
        set => _mark.Kind = value;
    }

    protected override void OnInteraction(bool pressChanged, bool hoverChanged) => Feedback(_frame, icon: true);

    protected override void Restyle()
    {
        _frame.WidthRequest = _frame.HeightRequest = _size;
        _frame.StrokeThickness = _framed ? Tokens.Stroke.Hairline : 0;
        _frame.StrokeInk = !IsEnabled ? Tokens.Key.Rule : IsHovered && _framed ? Tokens.Key.AccentText : Tokens.Key.Rule;
        _mark.Ink = !IsEnabled ? Tokens.Key.InkFaint : IsHovered ? Tokens.Key.AccentText : Tokens.Key.InkMuted;
    }
}

/// <summary>Styles shared by the date and time controls.</summary>
static class DateStyle
{
    /// <summary>Condensed 700 numerals: display-m 26 by default.</summary>
    public static TextStyle Numerals(double size) => new(FontRole.Display, size, 1, 700, 0);

    /// <summary>The weekday row and calendar meta: Mono 10, track-label, UPPERCASE.</summary>
    public static TextStyle Weekday(Palette p) => Tokens.Text.Meta.Tracked(p.IsExtremo ? .24 : .22);

    /// <summary>Width of one digit cell for fixed-width numerals in IBM Plex Sans Condensed.</summary>
    public static double DigitWidth(double size) => Math.Ceiling(size * .56);
}
