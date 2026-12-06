// Depends on: Controls/Kit.cs.
using System.Collections;

namespace StudioEli;

/// <summary>One column of a DataTable: how to read a cell from a row item, how wide it is and when it hides.</summary>
public sealed class DataColumn
{
    public required string Header { get; init; }
    public required Func<object, string?> Text { get; init; }
    /// <summary>Star or absolute width once the column is shown.</summary>
    public GridLength Width { get; init; } = GridLength.Star;
    /// <summary>The width the column needs before it can show.</summary>
    public double MinWidth { get; init; } = 96;
    /// <summary>Lower numbers stay longest as the table narrows. The first column should be 0.</summary>
    public int Priority { get; init; }
    /// <summary>Numbers and times align to the end.</summary>
    public TextAlignment Alignment { get; init; } = TextAlignment.Start;
    /// <summary>Makes the header a sort control. Null for columns that do not sort.</summary>
    public Func<object, IComparable?>? SortKey { get; init; }
    /// <summary>A colour token per cell: status columns. Null for ink.</summary>
    public Func<object, string?>? Tone { get; init; }
}

/// <summary>
/// DataTable is the virtualised table (K25): a tracked header, 36 px rows over hairlines, sortable columns with an
/// accent-text triangle, accent-dim selection with a 2 px accent edge, and columns that hide by priority as the
/// table narrows. Rows are realised as they scroll, so 5,000 rows cost only the visible ones.
/// </summary>
public class DataTable : ThemedView
{
    public static readonly BindableProperty ColumnsProperty = Prop<DataTable, IList<DataColumn>?>(nameof(Columns), null, structure: true);
    public static readonly BindableProperty ItemsSourceProperty = Prop<DataTable, IEnumerable?>(nameof(ItemsSource), null, structure: true);
    public static readonly BindableProperty SelectedItemProperty = Prop<DataTable, object?>(nameof(SelectedItem), null, BindingMode.TwoWay,
        changed: (t, _, n) => t.SelectionChanged?.Invoke(t, n));
    public static readonly BindableProperty EmptyViewProperty = Prop<DataTable, View?>(nameof(EmptyView), null, structure: true);

    public IList<DataColumn>? Columns { get => (IList<DataColumn>?)GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }
    public IEnumerable? ItemsSource { get => (IEnumerable?)GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public object? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    /// <summary>Shown when there are no rows: an EmptyState.</summary>
    public View? EmptyView { get => (View?)GetValue(EmptyViewProperty); set => SetValue(EmptyViewProperty, value); }

    /// <summary>The sorted column, or -1.</summary>
    public int SortColumn { get; private set; } = -1;
    public bool SortAscending { get; private set; } = true;

    public event EventHandler<object?>? SelectionChanged;
    /// <summary>The sort changed. The table has already reordered its rows.</summary>
    public event EventHandler? Sorted;

    readonly Grid _header = new() { HeightRequest = Tokens.Measure.TableRow, Padding = new Thickness(Tokens.Space.S12, 0) };
    readonly CollectionView _rows = new()
    {
        SelectionMode = SelectionMode.None,
        ItemSizingStrategy = ItemSizingStrategy.MeasureFirstItem,
        ItemsLayout = new LinearItemsLayout(ItemsLayoutOrientation.Vertical),
    };
    internal readonly HashSet<DataTableRow> Realised = [];
    internal int[] Visible = [];
    double _laidOutWidth;

    public DataTable()
    {
        var grid = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star)] };
        grid.Add(_header, 0, 0);
        grid.Add(Box.HRule(Tokens.Key.Line), 0, 1);
        grid.Add(_rows, 0, 2);
        Content = grid;
        SizeChanged += (_, _) =>
        {
            if (Math.Abs(Width - _laidOutWidth) < 1) return;
            _laidOutWidth = Width;
            Layout(force: false);
        };
        Ready();
    }

    internal void Select(object? item) => SelectedItem = item;

    /// <summary>Sorts by a column; a second call on the same column reverses the order.</summary>
    public void SortBy(int column)
    {
        var cols = Columns;
        if (cols is null || column < 0 || column >= cols.Count || cols[column].SortKey is null) return;
        SortAscending = SortColumn != column || !SortAscending;
        SortColumn = column;
        ApplySource();
        BuildHeader();
        Sorted?.Invoke(this, EventArgs.Empty);
    }

    protected override void Rebuild()
    {
        _rows.EmptyView = EmptyView;
        ApplySource();
        Layout(force: true);
    }

    void ApplySource()
    {
        var cols = Columns;
        if (ItemsSource is null || cols is null || SortColumn < 0 || SortColumn >= cols.Count || cols[SortColumn].SortKey is not { } key)
        {
            _rows.ItemsSource = ItemsSource;
            return;
        }
        var list = ItemsSource.Cast<object>().ToList();
        var comparer = Comparer<IComparable?>.Default;
        list.Sort((a, b) => SortAscending ? comparer.Compare(key(a), key(b)) : comparer.Compare(key(b), key(a)));
        _rows.ItemsSource = list;
    }

    /// <summary>Picks the columns that fit, by priority, and rebuilds the header and row template when that set changes.</summary>
    void Layout(bool force)
    {
        var cols = Columns ?? [];
        var available = (Width > 0 ? Width : double.PositiveInfinity) - 2 * Tokens.Space.S12;
        var used = 0d;
        var keep = new List<int>();
        foreach (var i in Enumerable.Range(0, cols.Count).OrderBy(i => cols[i].Priority).ThenBy(i => i))
        {
            if (keep.Count > 0 && used + cols[i].MinWidth > available) continue;
            used += cols[i].MinWidth;
            keep.Add(i);
        }
        keep.Sort();
        var next = keep.ToArray();
        if (!force && next.SequenceEqual(Visible)) return;
        Visible = next;
        BuildHeader();
        _rows.ItemTemplate = new DataTemplate(() => new DataTableRow(this));
    }

    internal ColumnDefinitionCollection Definitions()
    {
        var cols = Columns ?? [];
        var defs = new ColumnDefinitionCollection();
        foreach (var i in Visible) defs.Add(new ColumnDefinition(cols[i].Width));
        return defs;
    }

    void BuildHeader()
    {
        var cols = Columns ?? [];
        _header.Clear();
        _header.ColumnDefinitions = Definitions();
        _header.ColumnSpacing = Tokens.Space.S12;
        for (var c = 0; c < Visible.Length; c++)
        {
            var index = Visible[c];
            var col = cols[index];
            var sorted = SortColumn == index;
            var label = new TextBlock(Tokens.Text.ExLabel.Tracked(.16), sorted ? Tokens.Key.Ink : Tokens.Key.InkFaint, col.Header) { VerticalOptions = LayoutOptions.Center };
            var content = new HorizontalStackLayout
            {
                Spacing = Tokens.Space.S6,
                HorizontalOptions = col.Alignment == TextAlignment.End ? LayoutOptions.End : LayoutOptions.Start,
                Children = { label },
            };
            if (sorted) content.Add(new TriangleMark(6) { Direction = SortAscending ? MarkDirection.Up : MarkDirection.Down, Ink = Tokens.Key.AccentText });
            View cell = content;
            if (col.SortKey is not null)
            {
                var press = new Cell(content, c => label.Ink = sorted || c.Hovered ? Tokens.Key.Ink : Tokens.Key.InkFaint)
                {
                    HorizontalOptions = content.HorizontalOptions,
                };
                press.Interaction = c => c.Styler?.Invoke(c);
                press.Clicked += (_, _) => SortBy(index);
                SemanticProperties.SetDescription(press, col.Header);
                SemanticProperties.SetHint(press, sorted ? SortAscending ? "Sorted ascending" : "Sorted descending" : "Sort");
                cell = press;
            }
            else SemanticProperties.SetDescription(cell, col.Header);
            SemanticProperties.SetHeadingLevel(cell, SemanticHeadingLevel.Level3);
            _header.Add(cell, c);
        }
    }

    internal void RestyleRows()
    {
        foreach (var row in Realised) row.Restyle();
    }

    protected override void Restyle() => RestyleRows();

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(SelectedItem)) RestyleRows();
    }
}

/// <summary>A realised table row. Recycled by the collection as it scrolls.</summary>
sealed class DataTableRow : ContentView
{
    readonly DataTable _table;
    readonly TextBlock[] _cells;
    readonly Box _fill = new(null);
    readonly Box _edge = new(Tokens.Key.Accent) { WidthRequest = Tokens.Stroke.Indicator, HorizontalOptions = LayoutOptions.Start };
    bool _hovered;

    public DataTableRow(DataTable table)
    {
        _table = table;
        var cols = table.Columns ?? [];
        var grid = new Grid { ColumnDefinitions = table.Definitions(), ColumnSpacing = Tokens.Space.S12, Padding = new Thickness(Tokens.Space.S12, 0) };
        _cells = new TextBlock[table.Visible.Length];
        for (var c = 0; c < _cells.Length; c++)
        {
            var col = cols[table.Visible[c]];
            _cells[c] = new TextBlock(c == 0 ? Tokens.Text.Value : Tokens.Text.Meta.Tracked(.04), Tokens.Key.Ink)
            {
                HorizontalTextAlignment = col.Alignment,
                VerticalOptions = LayoutOptions.Center,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 1,
            };
            grid.Add(_cells[c], c);
        }
        HeightRequest = Tokens.Measure.TableRow;
        Content = new Grid { Children = { _fill, grid, _edge, Box.HRule(Tokens.Key.RuleFaint) } };

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => _table.Select(BindingContext);
        GestureRecognizers.Add(tap);
        var pointer = new PointerGestureRecognizer();
        pointer.PointerEntered += (_, _) => { _hovered = true; Restyle(); };
        pointer.PointerExited += (_, _) => { _hovered = false; Restyle(); };
        GestureRecognizers.Add(pointer);
        Loaded += (_, _) => _table.Realised.Add(this);
        Unloaded += (_, _) => _table.Realised.Remove(this);
        AutomationProperties.SetIsInAccessibleTree(this, true);
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        var item = BindingContext;
        var cols = _table.Columns ?? [];
        var spoken = new List<string>();
        for (var c = 0; c < _cells.Length && item is not null; c++)
        {
            var col = cols[_table.Visible[c]];
            var text = col.Text(item);
            _cells[c].Text = text;
            _cells[c].Ink = col.Tone?.Invoke(item) ?? (c == 0 ? Tokens.Key.Ink : Tokens.Key.InkMuted);
            spoken.Add($"{col.Header} {text}");
        }
        SemanticProperties.SetDescription(this, string.Join(", ", spoken));
        Restyle();
    }

    public void Restyle()
    {
        var selected = BindingContext is not null && Equals(BindingContext, _table.SelectedItem);
        _edge.IsVisible = selected;
        _fill.Ink = selected ? Tokens.Key.AccentDim : _hovered ? Tokens.Key.Surface : null;
        _fill.IsVisible = _fill.Ink is not null;
        SemanticProperties.SetHint(this, selected ? "Selected" : "");
    }
}
