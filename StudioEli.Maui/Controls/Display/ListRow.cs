// Depends on: Controls/Kit.cs.
namespace StudioEli;

/// <summary>
/// ListRow is the general list row (K23): an optional leading view, an index code, a title over a meta line
/// and an optional trailing view or value. Selected rows take the accent-dim fill and a 2 px accent edge.
/// 48 tall comfortable, 36 compact.
/// </summary>
public class ListRow : Pressable
{
    public static readonly BindableProperty TitleProperty = Prop<ListRow, string?>(nameof(Title), null);
    public static readonly BindableProperty MetaProperty = Prop<ListRow, string?>(nameof(Meta), null);
    public static readonly BindableProperty CodeProperty = Prop<ListRow, string?>(nameof(Code), null);
    public static readonly BindableProperty ValueProperty = Prop<ListRow, string?>(nameof(Value), null);
    public static readonly BindableProperty LeadingProperty = Prop<ListRow, View?>(nameof(Leading), null, structure: true);
    public static readonly BindableProperty TrailingProperty = Prop<ListRow, View?>(nameof(Trailing), null, structure: true);
    public static readonly BindableProperty IsSelectedProperty = Prop<ListRow, bool>(nameof(IsSelected), false);
    public static readonly BindableProperty HasChevronProperty = Prop<ListRow, bool>(nameof(HasChevron), false);
    public static readonly BindableProperty DensityProperty = Prop<ListRow, Density>(nameof(Density), Density.Comfortable);

    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Meta { get => (string?)GetValue(MetaProperty); set => SetValue(MetaProperty, value); }
    /// <summary>A short index in front of the title: 01, W-021.</summary>
    public string? Code { get => (string?)GetValue(CodeProperty); set => SetValue(CodeProperty, value); }
    /// <summary>A right-aligned value: a time, a size, a count.</summary>
    public string? Value { get => (string?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public View? Leading { get => (View?)GetValue(LeadingProperty); set => SetValue(LeadingProperty, value); }
    public View? Trailing { get => (View?)GetValue(TrailingProperty); set => SetValue(TrailingProperty, value); }
    public bool IsSelected { get => (bool)GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }
    /// <summary>A drill-in mark at the end.</summary>
    public bool HasChevron { get => (bool)GetValue(HasChevronProperty); set => SetValue(HasChevronProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }

    readonly Grid _grid = new()
    {
        ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto)],
        ColumnSpacing = Tokens.Space.S12,
    };
    readonly Box _fill = new(null);
    readonly Box _edge = new(Tokens.Key.Accent) { WidthRequest = Tokens.Stroke.Indicator, HorizontalOptions = LayoutOptions.Start };
    readonly ContentView _leading = new() { VerticalOptions = LayoutOptions.Center };
    readonly ContentView _trailing = new() { VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _code = new(Tokens.Text.Meta, Tokens.Key.InkFaint) { VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _title = new(Tokens.Text.Value) { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    readonly TextBlock _meta = new(Tokens.Text.Meta, Tokens.Key.InkMuted) { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    readonly TextBlock _value = new(Tokens.Text.Meta, Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.Center };
    readonly TriangleMark _chevron = new(6) { Ink = Tokens.Key.InkFaint };

    public ListRow()
    {
        var text = new VerticalStackLayout { Spacing = Tokens.Space.S2, VerticalOptions = LayoutOptions.Center, Children = { _title, _meta } };
        _grid.Add(_leading, 0);
        _grid.Add(_code, 1);
        _grid.Add(text, 2);
        _grid.Add(_value, 3);
        _grid.Add(_trailing, 4);
        _grid.Add(_chevron, 5);
        var rule = Box.HRule(Tokens.Key.RuleFaint);
        Content = new Grid { Children = { _fill, _grid, _edge, rule } };
        Ready();
    }

    protected override void Rebuild()
    {
        _leading.Content = Leading;
        _trailing.Content = Trailing;
    }

    protected override void OnInteraction(bool pressChanged, bool hoverChanged)
    {
        if (pressChanged) Feedback(_grid);
    }

    protected override void Restyle()
    {
        var p = Palette;
        var compact = Density == Density.Compact;
        HeightRequest = compact ? Tokens.Measure.TableRow : Tokens.Dens.RowComfortable;
        if (Platform.IsTouch) MinimumHeightRequest = Tokens.Sizes.Touch;
        _grid.Padding = new Thickness(Tokens.Space.S12, 0);
        _title.Type = p.IsExtremo ? Tokens.Text.ExRowTitle : Tokens.Text.Value;
        _title.Text = Title;
        _meta.Text = Meta;
        _meta.IsVisible = !compact && !string.IsNullOrEmpty(Meta);
        _code.Text = Code;
        _code.IsVisible = !string.IsNullOrEmpty(Code);
        _code.Ink = IsSelected ? Tokens.Key.AccentText : Tokens.Key.InkFaint;
        _value.Text = Value;
        _value.IsVisible = !string.IsNullOrEmpty(Value);
        _leading.IsVisible = Leading is not null;
        _trailing.IsVisible = Trailing is not null;
        _chevron.IsVisible = HasChevron;
        _title.Ink = IsEnabled ? Tokens.Key.Ink : Tokens.Key.InkFaint;
        _edge.IsVisible = IsSelected;
        _fill.Ink = IsSelected ? Tokens.Key.AccentDim : IsHovered && IsEnabled ? Tokens.Key.Surface : null;
        _fill.IsVisible = _fill.Ink is not null;
        SemanticProperties.SetDescription(this, string.Join(", ", new[] { Title, Meta, Value }.Where(s => !string.IsNullOrEmpty(s))));
        SemanticProperties.SetHint(this, IsSelected ? "Selected" : "");
    }
}
