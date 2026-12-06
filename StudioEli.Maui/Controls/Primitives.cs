using Microsoft.Maui.Controls.Shapes;

namespace StudioEli;

public enum Density
{
    /// <summary>Public web, client app, admin mobile.</summary>
    Comfortable,
    /// <summary>Desktop admin.</summary>
    Compact,
}

static class Platform
{
    /// <summary>True where fingers are the pointer: visible boxes under 44 are padded to the touch target.</summary>
    public static bool IsTouch => DeviceInfo.Idiom == DeviceIdiom.Phone || DeviceInfo.Idiom == DeviceIdiom.Tablet;
}

/// <summary>Base for the controls: holds the palette and restyles on theme or property change.</summary>
public abstract class ThemedView : ContentView, IThemed
{
    bool _ready;

    protected Palette Palette => Themed.GetPalette(this);

    protected ThemedView() => Themed.Attach(this);

    /// <summary>Call at the end of the constructor, once the visual tree exists.</summary>
    protected void Ready()
    {
        _ready = true;
        Rebuild();
        Restyle();
    }

    void IThemed.ApplyTheme(Palette palette) => Refresh();

    internal void Refresh(bool structure = false)
    {
        if (!_ready) return;
        if (structure) Rebuild();
        Restyle();
    }

    /// <summary>Recreates children that depend on a collection property.</summary>
    protected virtual void Rebuild() { }

    /// <summary>Sets every colour and state-dependent value from the palette and the current properties.</summary>
    protected abstract void Restyle();

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(IsEnabled)) Refresh();
    }

    protected static BindableProperty Prop<TOwner, T>(string name, T defaultValue,
        BindingMode mode = BindingMode.OneWay, bool structure = false, Action<TOwner, T, T>? changed = null)
        where TOwner : ThemedView =>
        BindableProperty.Create(name, typeof(T), typeof(TOwner), defaultValue, mode, propertyChanged: (b, o, n) =>
        {
            changed?.Invoke((TOwner)b, (T)o, (T)n);
            ((ThemedView)b).Refresh(structure);
        });
}

/// <summary>A label set in one of the system's type styles and one of its colour tokens.</summary>
public class TextBlock : Label, IThemed
{
    public static readonly BindableProperty TypeProperty = BindableProperty.Create(
        nameof(Type), typeof(TextStyle), typeof(TextBlock), Tokens.Text.Body,
        propertyChanged: (b, _, n) => ((TextBlock)b).Apply((TextStyle)n));
    public static readonly BindableProperty InkProperty = BindableProperty.Create(
        nameof(Ink), typeof(string), typeof(TextBlock), Tokens.Key.Ink,
        propertyChanged: (b, _, _) => ((TextBlock)b).ApplyTheme(Themed.GetPalette(b)));

    public TextStyle Type { get => (TextStyle)GetValue(TypeProperty); set => SetValue(TypeProperty, value); }
    /// <summary>Colour token of the text, or null to set TextColor directly.</summary>
    public string? Ink { get => (string?)GetValue(InkProperty); set => SetValue(InkProperty, value); }

    public TextBlock()
    {
        this.Apply(Type);
        LineBreakMode = LineBreakMode.TailTruncation;
        MaxLines = 1;
        VerticalTextAlignment = TextAlignment.Center;
        Themed.Attach(this);
        ApplyTheme(Themed.GetPalette(this));
    }

    public TextBlock(TextStyle type, string? ink = Tokens.Key.Ink, string? text = null) : this()
    {
        Type = type;
        Ink = ink;
        Text = text;
    }

    /// <summary>Lets the text wrap: body copy and multi-line display titles.</summary>
    public TextBlock Wrapping()
    {
        LineBreakMode = LineBreakMode.WordWrap;
        MaxLines = -1;
        LineHeight = Type.LineHeight;
        return this;
    }

    public void ApplyTheme(Palette palette)
    {
        if (Ink is { } key) TextColor = palette[key];
    }
}

/// <summary>A flat rectangle in a colour token: rules, fills, plates, markers.</summary>
public class Box : BoxView, IThemed
{
    public static readonly BindableProperty InkProperty = BindableProperty.Create(
        nameof(Ink), typeof(string), typeof(Box), Tokens.Key.Rule,
        propertyChanged: (b, _, _) => ((Box)b).ApplyTheme(Themed.GetPalette(b)));

    public string? Ink { get => (string?)GetValue(InkProperty); set => SetValue(InkProperty, value); }

    public Box()
    {
        CornerRadius = 0;
        Themed.Attach(this);
        ApplyTheme(Themed.GetPalette(this));
    }

    public Box(string? ink) : this() => Ink = ink;

    public static Box HRule(string ink = Tokens.Key.Rule) => new(ink) { HeightRequest = Tokens.Stroke.Hairline, VerticalOptions = LayoutOptions.End };
    public static Box VRule(string ink = Tokens.Key.Rule) => new(ink) { WidthRequest = Tokens.Stroke.Hairline, HorizontalOptions = LayoutOptions.Start };

    public void ApplyTheme(Palette palette)
    {
        if (Ink is { } key) Color = palette[key];
    }
}

/// <summary>A square, hairline frame. Radius is always 0.</summary>
public class Panel : Border, IThemed
{
    string? _stroke = Tokens.Key.Rule, _fill;

    public string? StrokeInk { get => _stroke; set { _stroke = value; ApplyTheme(Themed.GetPalette(this)); } }
    public string? FillInk { get => _fill; set { _fill = value; ApplyTheme(Themed.GetPalette(this)); } }

    public Panel()
    {
        StrokeShape = new Rectangle();
        StrokeThickness = Tokens.Stroke.Hairline;
        Padding = 0;
        Themed.Attach(this);
        ApplyTheme(Themed.GetPalette(this));
    }

    public void ApplyTheme(Palette palette)
    {
        Stroke = _stroke is { } s ? new SolidColorBrush(palette[s]) : null;
        BackgroundColor = _fill is { } f ? palette[f] : Colors.Transparent;
    }
}

/// <summary>A drawing surface whose paint callback receives the palette and repaints on theme change.</summary>
public class Canvas : GraphicsView, IThemed, IDrawable
{
    public Action<ICanvas, RectF, Palette>? Paint { get; set; }

    public Canvas()
    {
        Drawable = this;
        BackgroundColor = Colors.Transparent;
        InputTransparent = true;
        Themed.Attach(this);
    }

    public Canvas(Action<ICanvas, RectF, Palette> paint) : this() => Paint = paint;

    public void ApplyTheme(Palette palette) => Invalidate();

    void IDrawable.Draw(ICanvas canvas, RectF dirtyRect) => Paint?.Invoke(canvas, dirtyRect, Themed.GetPalette(this));

    /// <summary>The M-02 dither: .5 px dots of white at .55 on a 3 px pitch, the layer at .16.</summary>
    internal static void Dither(ICanvas canvas, RectF rect)
    {
        var pitch = (float)Tokens.Motif.DitherPitch;
        canvas.FillColor = Colors.White.WithAlpha(.55f * .16f);
        for (var y = rect.Top + pitch / 2; y < rect.Bottom; y += pitch)
            for (var x = rect.Left + pitch / 2; x < rect.Right; x += pitch)
                canvas.FillRectangle(x - .5f, y - .5f, 1, 1);
    }
}

/// <summary>A pressable cell styled by its owner: tabs, segments, rows.</summary>
sealed class Cell : Pressable
{
    public Action<Cell>? Styler { get; set; }
    public Action<Cell>? Interaction { get; set; }
    public bool Hovered => IsHovered;
    public bool Pressed => IsPressed;

    public Cell(View content, Action<Cell>? style = null)
    {
        Content = content;
        Styler = style;
        Ready();
    }

    public void Press(VisualElement target, bool icon = false) => Feedback(target, icon);

    protected override void OnInteraction(bool pressChanged, bool hoverChanged) => Interaction?.Invoke(this);
    protected override void Restyle() => Styler?.Invoke(this);
}

/// <summary>A grid that keeps a width to height ratio, so media reserves its space before it loads.</summary>
sealed class AspectBox : Grid
{
    double _ratio = 1;

    public double Ratio { get => _ratio; set { _ratio = value; Fit(); } }

    public AspectBox()
    {
        IsClippedToBounds = true;
        SizeChanged += (_, _) => Fit();
    }

    void Fit()
    {
        if (Width <= 0 || _ratio <= 0) return;
        var h = Width / _ratio;
        if (Math.Abs(HeightRequest - h) > .5) HeightRequest = h;
    }
}
