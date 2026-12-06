// Depends on: Controls/Actions.cs (Button), Controls/Overlays/Menu.cs (split variant)
namespace StudioEli;

/// <summary>
/// ButtonGroup joins related actions into one bar (04b): no gap, neighbouring 1 px frames collapse into one.
/// It runs actions; it does not hold a selection (use Segmented for that).
/// </summary>
public class ButtonGroup : ThemedView
{
    public static readonly BindableProperty ButtonsProperty = Prop<ButtonGroup, IList<Button>?>(nameof(Buttons), null, structure: true);
    public static readonly BindableProperty OrientationProperty = Prop<ButtonGroup, StackOrientation>(nameof(Orientation), StackOrientation.Horizontal);

    public IList<Button>? Buttons { get => (IList<Button>?)GetValue(ButtonsProperty); set => SetValue(ButtonsProperty, value); }
    public StackOrientation Orientation { get => (StackOrientation)GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }

    readonly StackLayout _stack = new();

    public ButtonGroup()
    {
        Content = _stack;
        HorizontalOptions = LayoutOptions.Start;
        Ready();
    }

    protected override void Rebuild()
    {
        _stack.Clear();
        foreach (var button in Buttons ?? []) _stack.Add(button);
    }

    protected override void Restyle()
    {
        var vertical = Orientation == StackOrientation.Vertical;
        _stack.Orientation = Orientation;
        // Each frame overlaps the previous one by its stroke: two hairlines draw as one.
        _stack.Spacing = -Tokens.Stroke.Hairline;
        foreach (var view in _stack.Children.OfType<View>())
            view.HorizontalOptions = vertical ? LayoutOptions.Fill : LayoutOptions.Start;
    }
}

/// <summary>
/// SplitButton is a ButtonGroup of a main action and a ▾ cell that opens a Menu of related actions.
/// </summary>
public class SplitButton : ThemedView
{
    public static readonly BindableProperty TextProperty = Prop<SplitButton, string>(nameof(Text), "");
    public static readonly BindableProperty VariantProperty = Prop<SplitButton, ButtonVariant>(nameof(Variant), ButtonVariant.Secondary);
    public static readonly BindableProperty DensityProperty = Prop<SplitButton, Density>(nameof(Density), Density.Comfortable);
    public static readonly BindableProperty ItemsProperty = Prop<SplitButton, IList<MenuAction>?>(nameof(Items), null);

    /// <summary>The main action's label.</summary>
    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public ButtonVariant Variant { get => (ButtonVariant)GetValue(VariantProperty); set => SetValue(VariantProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }
    /// <summary>The related actions in the menu.</summary>
    public IList<MenuAction>? Items { get => (IList<MenuAction>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }

    /// <summary>The main action ran.</summary>
    public event EventHandler? Clicked;

    readonly Button _main = new();
    readonly Button _more = new() { Icon = IconKind.Chevd, AccessibleName = "More options" };
    readonly Menu _menu = new();

    public SplitButton()
    {
        _main.Clicked += (_, _) => Clicked?.Invoke(this, EventArgs.Empty);
        _more.Clicked += (_, _) =>
        {
            if (_menu.IsOpen) _menu.IsOpen = false;
            else
            {
                _menu.Items = Items;
                _menu.Open(this);
            }
        };
        Content = new ButtonGroup { Buttons = [_main, _more] };
        HorizontalOptions = LayoutOptions.Start;
        Ready();
    }

    /// <summary>The main action's command.</summary>
    public System.Windows.Input.ICommand? Command { get => _main.Command; set => _main.Command = value; }

    protected override void Restyle()
    {
        _main.Text = Text;
        _main.Variant = _more.Variant = Variant;
        _main.Density = _more.Density = Density;
        _main.IsEnabled = _more.IsEnabled = IsEnabled;
    }
}
