// Depends on: Controls/Kit.cs.
namespace StudioEli;

/// <summary>
/// CategoryStrip runs the site's categories across the page between two rules (T15, W01): display-type words joined by
/// accent squares, drifting toward the start edge in an 18 s marquee. Under reduced motion, or while the window is
/// hidden, it stops and becomes a horizontally scrollable row. Each word is a link.
/// </summary>
public class CategoryStrip : ThemedView
{
    public static readonly BindableProperty ItemsProperty = Prop<CategoryStrip, IList<string>?>(nameof(Items), null, structure: true);
    public static readonly BindableProperty IsMovingProperty = Prop<CategoryStrip, bool>(nameof(IsMoving), true,
        changed: (s, _, n) => s._loop.IsWanted = n);

    public IList<string>? Items { get => (IList<string>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public bool IsMoving { get => (bool)GetValue(IsMovingProperty); set => SetValue(IsMovingProperty, value); }

    /// <summary>A category was pressed. The argument is its index in Items.</summary>
    public event EventHandler<int>? ItemClicked;

    readonly HorizontalStackLayout _track = new() { Spacing = Tokens.Space.S24, Padding = new Thickness(Tokens.Space.S24, Tokens.Space.S16) };
    readonly ScrollView _scroll;
    readonly AmbientLoop _loop;
    readonly List<TextBlock> _words = [];
    double _run;

    public CategoryStrip()
    {
        _scroll = new ScrollView { Orientation = ScrollOrientation.Horizontal, HorizontalScrollBarVisibility = ScrollBarVisibility.Never, Content = _track };
        _loop = new AmbientLoop(this, "se-marquee", s =>
        {
            // The track holds the items twice; one run is the width of the first copy.
            if (_run <= 0) _run = _track.Width / 2;
            if (_run <= 0) return;
            var x = s * 1000 / Tokens.Loop.Marquee % 1 * _run;
            _track.TranslationX = FlowDirection == FlowDirection.RightToLeft ? x : -x;
        });
        _track.SizeChanged += (_, _) => _run = _track.Width / 2;
        var root = new Grid { Children = { _scroll, Box.HRule() } };
        var top = Box.HRule();
        top.VerticalOptions = LayoutOptions.Start;
        root.Add(top);
        Content = root;
        Loaded += (_, _) => Sync();
        Ready();
        _loop.IsWanted = IsMoving;
    }

    void Sync()
    {
        _loop.Sync();
        // A still strip scrolls by hand instead.
        _scroll.Orientation = _loop.IsRunning ? ScrollOrientation.Neither : ScrollOrientation.Horizontal;
        if (!_loop.IsRunning) _track.TranslationX = 0;
    }

    protected override void Rebuild()
    {
        _track.Clear();
        _words.Clear();
        var items = Items ?? [];
        for (var copy = 0; copy < 2; copy++)
        {
            for (var i = 0; i < items.Count; i++)
            {
                var word = new TextBlock(Tokens.Text.DisplayL, null, items[i]) { VerticalOptions = LayoutOptions.Center };
                _words.Add(word);
                var index = i;
                var cell = new Cell(word, c => word.Ink = c.Hovered ? Tokens.Key.AccentText : Tokens.Key.Ink);
                cell.Interaction = c => c.Styler?.Invoke(c);
                cell.Clicked += (_, _) => ItemClicked?.Invoke(this, index);
                SemanticProperties.SetDescription(cell, items[i]);
                // The second copy only fills the loop; assistive technology reads the first.
                if (copy == 1) DisplayParts.Decorative(cell);
                _track.Add(cell);
                _track.Add(DisplayParts.Square(Tokens.Key.Accent, 8));
            }
        }
        _run = 0;
    }

    protected override void Restyle()
    {
        var type = Palette.IsExtremo ? Tokens.Text.ExTitle : Tokens.Text.DisplayL;
        foreach (var w in _words) w.Type = type;
        Sync();
    }
}
