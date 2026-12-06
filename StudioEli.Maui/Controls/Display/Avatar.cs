// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>Avatar is a person's square: their picture, or their initials on elevated (K22). Never round.</summary>
public class Avatar : ThemedView
{
    public static readonly BindableProperty InitialsProperty = Prop<Avatar, string?>(nameof(Initials), null);
    public static readonly BindableProperty SourceProperty = Prop<Avatar, ImageSource?>(nameof(Source), null);
    public static readonly BindableProperty SizeProperty = Prop<Avatar, double>(nameof(Size), 28d);
    public static readonly BindableProperty NameProperty = Prop<Avatar, string?>(nameof(Name), null);

    /// <summary>One or two letters. Shown when there is no picture.</summary>
    public string? Initials { get => (string?)GetValue(InitialsProperty); set => SetValue(InitialsProperty, value); }
    public ImageSource? Source { get => (ImageSource?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    /// <summary>24 in rows, 28 in rails and messages, 40 to 64 in profiles.</summary>
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    /// <summary>The person's name, spoken in place of the initials.</summary>
    public string? Name { get => (string?)GetValue(NameProperty); set => SetValue(NameProperty, value); }

    readonly Panel _frame = new() { StrokeInk = Tokens.Key.Rule, FillInk = Tokens.Key.Elevated };
    readonly TextBlock _initials = new(Tokens.Text.Label.Tracked(.08) with { Weight = 600 }) { HorizontalTextAlignment = TextAlignment.Center, HorizontalOptions = LayoutOptions.Center };
    readonly Image _image = new() { Aspect = Aspect.AspectFill };

    public Avatar()
    {
        _frame.Content = new Grid { IsClippedToBounds = true, Children = { _initials, _image } };
        Content = _frame;
        HorizontalOptions = LayoutOptions.Start;
        VerticalOptions = LayoutOptions.Center;
        Ready();
    }

    protected override void Restyle()
    {
        _frame.WidthRequest = _frame.HeightRequest = Size;
        _image.Source = Source;
        _image.IsVisible = Source is not null;
        _initials.Text = Initials;
        _initials.IsVisible = Source is null;
        // Mono 600 at 40 percent of the square, floored at the 10 px minimum.
        _initials.Type = _initials.Type.At(Math.Max(10, Math.Round(Size * .4)));
        SemanticProperties.SetDescription(this, Name ?? Initials ?? "");
    }
}
