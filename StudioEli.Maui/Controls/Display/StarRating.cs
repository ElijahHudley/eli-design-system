// Depends on: Controls/Kit.cs.
namespace StudioEli;

/// <summary>StarRating shows or sets a 0 to 5 rating (K19). Set stars fill in accent-text; empty stars are 1 px outlines.</summary>
public class StarRating : ThemedView
{
    public static readonly BindableProperty ValueProperty = Prop<StarRating, int>(nameof(Value), 0, BindingMode.TwoWay,
        changed: (s, _, n) => s.ValueChanged?.Invoke(s, n));
    public static readonly BindableProperty MaximumProperty = Prop<StarRating, int>(nameof(Maximum), 5);
    public static readonly BindableProperty IsEditableProperty = Prop<StarRating, bool>(nameof(IsEditable), false);
    public static readonly BindableProperty StarSizeProperty = Prop<StarRating, double>(nameof(StarSize), 10d);

    public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public int Maximum { get => (int)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    /// <summary>Lets a tap or click set the value. Tapping the current value clears it.</summary>
    public bool IsEditable { get => (bool)GetValue(IsEditableProperty); set => SetValue(IsEditableProperty, value); }
    /// <summary>Star size: 10 in grid captions, 14 to 18 in editors.</summary>
    public double StarSize { get => (double)GetValue(StarSizeProperty); set => SetValue(StarSizeProperty, value); }

    public event EventHandler<int>? ValueChanged;

    readonly Canvas _stars = new() { InputTransparent = false, HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Center };

    public StarRating()
    {
        _stars.Paint = (canvas, rect, p) =>
        {
            var n = Math.Max(1, Maximum);
            var pitch = rect.Width / n;
            var radius = (float)Math.Min(StarSize, pitch) / 2;
            canvas.FillColor = canvas.StrokeColor = IsEnabled ? p.AccentText : p.InkFaint;
            for (var i = 0; i < n; i++)
                DisplayGlyphs.Star(canvas, rect.Left + pitch * (i + .5f), rect.Center.Y, radius, i < Value);
        };
        _stars.EndInteraction += (_, e) =>
        {
            if (!IsEditable || !IsEnabled || e.Touches.Length == 0 || _stars.Width <= 0) return;
            var n = Math.Max(1, Maximum);
            var picked = Math.Clamp((int)(e.Touches[0].X / (_stars.Width / n)) + 1, 1, n);
            Value = picked == Value ? 0 : picked;
        };
        Content = _stars;
        HorizontalOptions = LayoutOptions.Start;
        Ready();
    }

    protected override void Restyle()
    {
        var n = Math.Max(1, Maximum);
        var pitch = StarSize + (IsEditable ? Tokens.Space.S8 : Tokens.Space.S2);
        _stars.WidthRequest = n * pitch;
        _stars.HeightRequest = IsEditable && Platform.IsTouch ? Tokens.Sizes.Touch : StarSize + Tokens.Space.S4;
        _stars.Invalidate();
        SemanticProperties.SetDescription(this, Value == 1 ? "1 star" : $"{Value} stars");
        SemanticProperties.SetHint(this, IsEditable ? $"Rating out of {n}" : "");
    }
}

public enum Flag
{
    None,
    /// <summary>PICK on an accent plate.</summary>
    Pick,
    /// <summary>REJ on an error plate. Rejected frames also dim in grids.</summary>
    Reject,
}

/// <summary>FlagBadge states the pick or reject flag of a frame (K19). The word carries the meaning; the plate is secondary.</summary>
public class FlagBadge : ThemedView
{
    public static readonly BindableProperty FlagProperty = Prop<FlagBadge, Flag>(nameof(Flag), Flag.Pick);
    public static readonly BindableProperty PickTextProperty = Prop<FlagBadge, string>(nameof(PickText), "Pick");
    public static readonly BindableProperty RejectTextProperty = Prop<FlagBadge, string>(nameof(RejectText), "Rej");

    public Flag Flag { get => (Flag)GetValue(FlagProperty); set => SetValue(FlagProperty, value); }
    public string PickText { get => (string)GetValue(PickTextProperty); set => SetValue(PickTextProperty, value); }
    public string RejectText { get => (string)GetValue(RejectTextProperty); set => SetValue(RejectTextProperty, value); }

    readonly Panel _plate = new() { StrokeThickness = 0, Padding = new Thickness(Tokens.Space.S6, Tokens.Space.S2) };
    readonly TextBlock _label = new(Tokens.Text.ExLabel.Tracked(.16));

    public FlagBadge()
    {
        _plate.Content = _label;
        Content = _plate;
        HorizontalOptions = LayoutOptions.Start;
        VerticalOptions = LayoutOptions.Start;
        Ready();
    }

    protected override void Restyle()
    {
        _plate.IsVisible = Flag != Flag.None;
        var pick = Flag == Flag.Pick;
        _label.Text = pick ? PickText : RejectText;
        _plate.FillInk = pick ? Tokens.Key.Accent : Tokens.Key.StatusError;
        _label.Ink = pick ? Tokens.Key.OnAccent : Tokens.Key.Bg;
        SemanticProperties.SetDescription(this, pick ? "Picked" : Flag == Flag.Reject ? "Rejected" : "");
    }
}

public enum ColorLabel
{
    None,
    Red,
    Yellow,
    Green,
    Blue,
    Purple,
}

/// <summary>LabelSquare is the colour label of a frame (K19): a solid square. Its name is spoken, so the label never rests on colour alone.</summary>
public class LabelSquare : ThemedView
{
    public static readonly BindableProperty LabelProperty = Prop<LabelSquare, ColorLabel>(nameof(Label), ColorLabel.Red);
    public static readonly BindableProperty SizeProperty = Prop<LabelSquare, double>(nameof(Size), 10d);

    public ColorLabel Label { get => (ColorLabel)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>8 to 12.</summary>
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    readonly Box _square = new();

    public LabelSquare()
    {
        Content = _square;
        HorizontalOptions = LayoutOptions.Start;
        VerticalOptions = LayoutOptions.Start;
        Ready();
    }

    /// <summary>The token each label is drawn in. Labels map onto status and accent roles so no colour is literal.</summary>
    public static string KeyFor(ColorLabel label) => label switch
    {
        ColorLabel.Red => Tokens.Key.StatusError,
        ColorLabel.Yellow => Tokens.Key.StatusWarn,
        ColorLabel.Green => Tokens.Key.StatusLive,
        ColorLabel.Blue => Tokens.Key.AccentSignal,
        _ => Tokens.Key.AccentUltra,
    };

    protected override void Restyle()
    {
        _square.IsVisible = Label != ColorLabel.None;
        _square.WidthRequest = _square.HeightRequest = Size;
        _square.Ink = KeyFor(Label);
        SemanticProperties.SetDescription(this, $"{Label} label");
    }
}
