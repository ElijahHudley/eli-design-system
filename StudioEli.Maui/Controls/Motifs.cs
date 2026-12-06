namespace StudioEli;

/// <summary>Slab is the full-bleed accent field at the top of root screens (M-01, the angle cut). One per screen or section.</summary>
public class Slab : ThemedView
{
    public static readonly BindableProperty EyebrowProperty = Prop<Slab, string?>(nameof(Eyebrow), null);
    public static readonly BindableProperty TitleProperty = Prop<Slab, string?>(nameof(Title), null);
    public static readonly BindableProperty CutProperty = Prop<Slab, double>(nameof(Cut), Tokens.Motif.SlabCut);
    public static readonly BindableProperty TitleTypeProperty = Prop<Slab, TextStyle>(nameof(TitleType), Tokens.Text.ExDisplayM);
    public static readonly BindableProperty ChildProperty = Prop<Slab, View?>(nameof(Child), null, changed: (s, _, n) => s._slot.Content = n);

    public string? Eyebrow { get => (string?)GetValue(EyebrowProperty); set => SetValue(EyebrowProperty, value); }
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>How far bottom-left extends below bottom-right: 18 to 22 phone, 26 desktop.</summary>
    public double Cut { get => (double)GetValue(CutProperty); set => SetValue(CutProperty, value); }
    /// <summary>ex-display-m on phone, ex-display-l on desktop.</summary>
    public TextStyle TitleType { get => (TextStyle)GetValue(TitleTypeProperty); set => SetValue(TitleTypeProperty, value); }
    /// <summary>Content under the title. Text on the slab is on-accent.</summary>
    public View? Child { get => (View?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }

    readonly Canvas _field = new();
    readonly TextBlock _eyebrow = new(Tokens.Text.ExLabel, Tokens.Key.OnAccent);
    readonly TextBlock _title = new(Tokens.Text.ExDisplayM, Tokens.Key.OnAccent);
    readonly ContentView _slot = new();
    readonly VerticalStackLayout _stack;

    public Slab()
    {
        _title.Wrapping();
        _field.Paint = (canvas, rect, p) =>
        {
            var path = new PathF();
            path.MoveTo(rect.Left, rect.Top);
            path.LineTo(rect.Right, rect.Top);
            path.LineTo(rect.Right, rect.Bottom - (float)Cut);
            path.LineTo(rect.Left, rect.Bottom);
            path.Close();
            canvas.ClipPath(path);
            canvas.FillColor = p.Accent;
            canvas.FillRectangle(rect);
            Canvas.Dither(canvas, rect);
        };
        _stack = new VerticalStackLayout { Spacing = Tokens.Space.S8, Children = { _eyebrow, _title, _slot } };
        Content = new Grid { Children = { _field, _stack } };
        Ready();
    }

    protected override void Restyle()
    {
        _stack.Padding = new Thickness(Tokens.Space.S22, Tokens.Space.S22, Tokens.Space.S22, Tokens.Space.S22 + Cut);
        _eyebrow.Text = Eyebrow;
        _eyebrow.IsVisible = !string.IsNullOrEmpty(Eyebrow);
        _title.Type = TitleType;
        _title.Wrapping();
        _title.Text = Title;
        _title.IsVisible = !string.IsNullOrEmpty(Title);
        _slot.IsVisible = Child is not null;
        _field.Invalidate();
    }
}

/// <summary>SectionMarker opens every content section (M-05): hot badge, tracked label, rule, trailing code or action.</summary>
public class SectionMarker : ThemedView
{
    public static readonly BindableProperty IndexProperty = Prop<SectionMarker, string?>(nameof(Index), null);
    public static readonly BindableProperty LabelProperty = Prop<SectionMarker, string>(nameof(Label), "");
    public static readonly BindableProperty CodeProperty = Prop<SectionMarker, string?>(nameof(Code), null);
    public static readonly BindableProperty ActionTextProperty = Prop<SectionMarker, string?>(nameof(ActionText), null);

    /// <summary>The badge index: 01.</summary>
    public string? Index { get => (string?)GetValue(IndexProperty); set => SetValue(IndexProperty, value); }
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>A trailing code in ink-faint: S-001. Decoration, hidden from assistive technology.</summary>
    public string? Code { get => (string?)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    /// <summary>A trailing verb in accent-text: SEE ALL. It wins over Code.</summary>
    public string? ActionText { get => (string?)GetValue(ActionTextProperty); set => SetValue(ActionTextProperty, value); }

    public event EventHandler? ActionClicked;

    readonly Box _badgeFill = new(Tokens.Key.Hot);
    readonly TextBlock _badge = new(Tokens.Text.ExLabel.Tracked(0), Tokens.Key.OnAccent) { Margin = new Thickness(Tokens.Space.S4, 3) };
    readonly Grid _badgeBox;
    readonly TextBlock _label = new(Tokens.Text.ExLabel, Tokens.Key.InkDim);
    readonly TextBlock _code = new(Tokens.Text.ExMeta, Tokens.Key.InkFaint);
    readonly TextBlock _action = new(Tokens.Text.ExMeta, Tokens.Key.AccentText);
    readonly Cell _actionCell;

    public SectionMarker()
    {
        _badgeBox = new Grid { VerticalOptions = LayoutOptions.Center, Children = { _badgeFill, _badge } };
        _actionCell = new Cell(_action) { VerticalOptions = LayoutOptions.Center };
        _actionCell.Clicked += (_, _) => ActionClicked?.Invoke(this, EventArgs.Empty);
        AutomationProperties.SetIsInAccessibleTree(_code, false);
        SemanticProperties.SetHeadingLevel(_label, SemanticHeadingLevel.Level2);

        var row = new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)],
            ColumnSpacing = Tokens.Space.S10,
        };
        row.Add(_badgeBox, 0);
        row.Add(_label, 1);
        row.Add(new Box { HeightRequest = Tokens.Stroke.Hairline, VerticalOptions = LayoutOptions.Center }, 2);
        row.Add(_code, 3);
        row.Add(_actionCell, 4);
        Content = row;
        Ready();
    }

    protected override void Restyle()
    {
        var hasAction = !string.IsNullOrEmpty(ActionText);
        _badge.Text = Index;
        _badgeBox.IsVisible = !string.IsNullOrEmpty(Index);
        _label.Text = Label;
        _code.Text = Code;
        _code.IsVisible = !hasAction && !string.IsNullOrEmpty(Code);
        _action.Text = ActionText;
        _actionCell.IsVisible = hasAction;
        if (hasAction) SemanticProperties.SetDescription(_actionCell, ActionText);
    }
}

public enum HazardKind
{
    /// <summary>UI: ink 6 on 6 at .8, 7 tall. Queue, sidebar, footers.</summary>
    Ink,
    /// <summary>Identity and web footer: hot 7 on 7.</summary>
    Hot,
}

/// <summary>HazardStripe is the 45 degree stripe that frames a surface (M-03). It never fills a field.</summary>
public class HazardStripe : Canvas
{
    public static readonly BindableProperty KindProperty = BindableProperty.Create(
        nameof(Kind), typeof(HazardKind), typeof(HazardStripe), HazardKind.Ink, propertyChanged: (b, _, _) => ((HazardStripe)b).Invalidate());

    public HazardKind Kind { get => (HazardKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }

    public HazardStripe()
    {
        HeightRequest = 7;
        AutomationProperties.SetIsInAccessibleTree(this, false);
        Paint = (canvas, rect, p) =>
        {
            var hot = Kind == HazardKind.Hot;
            // Band and gap are measured across the stripe; along the edge they are sqrt(2) wider.
            var band = (hot ? 7f : 6f) * MathF.Sqrt(2);
            canvas.FillColor = hot ? p.Hot : p.Ink.MultiplyAlpha(.8f);
            canvas.ClipRectangle(rect);
            for (var x = rect.Left - rect.Height - band; x < rect.Right; x += band * 2)
            {
                var path = new PathF();
                path.MoveTo(x, rect.Top);
                path.LineTo(x + band, rect.Top);
                path.LineTo(x + band + rect.Height, rect.Bottom);
                path.LineTo(x + rect.Height, rect.Bottom);
                path.Close();
                canvas.FillPath(path);
            }
        };
    }
}

public enum BracketKind
{
    /// <summary>Product UI: 14 arm, 1.5 stroke, accent-text.</summary>
    Product,
    /// <summary>Identity: 16 arm, 4 stroke, accent.</summary>
    Identity,
    /// <summary>On an accent slab: black.</summary>
    OnSlab,
}

/// <summary>CornerBrackets mark an image or screenshot (M-04): four L-shaped arms sitting 5 px outside the frame.</summary>
public class CornerBrackets : ThemedView
{
    public static readonly BindableProperty KindProperty = Prop<CornerBrackets, BracketKind>(nameof(Kind), BracketKind.Product);
    public static readonly BindableProperty ChildProperty = Prop<CornerBrackets, View?>(nameof(Child), null, changed: (c, _, n) => c._slot.Content = n);

    public BracketKind Kind { get => (BracketKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }
    /// <summary>The framed image or screenshot.</summary>
    public View? Child { get => (View?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }

    const double Outside = 5;

    readonly ContentView _slot = new() { Margin = Outside };
    readonly Canvas _arms = new();

    public CornerBrackets()
    {
        AutomationProperties.SetIsInAccessibleTree(_arms, false);
        _arms.Paint = (canvas, rect, p) =>
        {
            var identity = Kind == BracketKind.Identity;
            var arm = identity ? 16f : (float)Tokens.Motif.BracketArm;
            var stroke = identity ? 4f : (float)Tokens.Motif.BracketStroke;
            canvas.StrokeColor = Kind switch { BracketKind.Identity => p.Accent, BracketKind.OnSlab => p.OnAccent, _ => p.AccentText };
            canvas.StrokeSize = stroke;
            canvas.StrokeLineCap = LineCap.Butt;
            canvas.StrokeLineJoin = LineJoin.Miter;
            var r = rect.Inflate(-stroke / 2, -stroke / 2);
            foreach (var (x, y, dx, dy) in new[] { (r.Left, r.Top, 1, 1), (r.Right, r.Top, -1, 1), (r.Left, r.Bottom, 1, -1), (r.Right, r.Bottom, -1, -1) })
            {
                var path = new PathF();
                path.MoveTo(x + dx * (arm - stroke / 2), y);
                path.LineTo(x, y);
                path.LineTo(x, y + dy * (arm - stroke / 2));
                canvas.DrawPath(path);
            }
        };
        Content = new Grid { Children = { _slot, _arms } };
        Ready();
    }

    protected override void Restyle() => _arms.Invalidate();
}

public record Stat(string Label, string Value, string? Delta = null);

/// <summary>StatGrid shows 2 to 4 numbers in one bordered strip (C-08).</summary>
public class StatGrid : ThemedView
{
    public static readonly BindableProperty ItemsProperty = Prop<StatGrid, IList<Stat>?>(nameof(Items), null, structure: true);

    /// <summary>The values come from data, never invented. Keep the sign on the delta.</summary>
    public IList<Stat>? Items { get => (IList<Stat>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }

    readonly Grid _grid = new();

    public StatGrid()
    {
        Content = new Panel { Content = _grid };
        Ready();
    }

    protected override void Rebuild()
    {
        _grid.Clear();
        _grid.ColumnDefinitions.Clear();
        var items = Items ?? [];
        for (var i = 0; i < items.Count; i++)
        {
            var (label, value, delta) = items[i];
            _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            var cell = new VerticalStackLayout
            {
                Padding = Tokens.Space.S8,
                Children =
                {
                    new TextBlock(Tokens.Text.ExLabel.Tracked(.2), Tokens.Key.InkFaint, label),
                    new TextBlock(Tokens.Text.ExStat, Tokens.Key.Ink, value) { Margin = new Thickness(0, Tokens.Space.S4, 0, Tokens.Space.S2) },
                },
            };
            if (!string.IsNullOrEmpty(delta))
                cell.Add(new TextBlock(Tokens.Text.ExMeta.Tracked(0), delta.StartsWith('+') ? Tokens.Key.StatusLiveText : Tokens.Key.InkFaint, delta));
            SemanticProperties.SetDescription(cell, string.IsNullOrEmpty(delta) ? $"{label} {value}" : $"{label} {value}, {delta}");
            _grid.Add(cell, i);
            if (i > 0) _grid.Add(Box.VRule(), i);
        }
    }

    protected override void Restyle() { }
}
