// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>Spacer is an empty block of a space token: a deliberate pause in a Stack or Inline.</summary>
public class Spacer : BoxView
{
    public static readonly BindableProperty SizeProperty = BindableProperty.Create(
        nameof(Size), typeof(double), typeof(Spacer), Tokens.Space.S16, propertyChanged: (b, _, n) => ((Spacer)b).WidthRequest = ((Spacer)b).HeightRequest = (double)n);

    /// <summary>The space it takes on both axes: a space token.</summary>
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    public Spacer()
    {
        Color = Colors.Transparent;
        WidthRequest = HeightRequest = Size;
        InputTransparent = true;
        AutomationProperties.SetIsInAccessibleTree(this, false);
    }

    public Spacer(double size) : this() => Size = size;
}
