// Depends on: Controls/Overlays/Dialog.cs, Controls/Overlays/Tooltip.cs (KeyHint), Controls/Forms.cs (BareEntry), Controls/Inputs/KeyInput.cs, Controls/Icon.cs
namespace StudioEli;

/// <summary>One command in a CommandPalette.</summary>
public sealed record CommandItem(string Label, Action Invoked)
{
    /// <summary>Group heading the command is listed under, such as NAVIGATE.</summary>
    public string? Group { get; init; }
    /// <summary>Shortcut shown as a KeyHint at the trailing edge.</summary>
    public string? Shortcut { get; init; }
    /// <summary>Extra words the search matches but does not show.</summary>
    public string? Keywords { get; init; }
}

/// <summary>
/// CommandPalette finds and runs a command by name (04b): a centred 520 panel (a full-height sheet on a phone)
/// with its own search row and grouped results. Return runs the highlighted row, which starts on the first
/// match. Up / Down / Home / End move the highlight while focus is on the results.
/// <code>await palette.ShowAsync(trigger, ct);</code>
/// </summary>
public class CommandPalette : Dialog
{
    public static readonly BindableProperty CommandsProperty = Prop<CommandPalette, IList<CommandItem>?>(nameof(Commands), null,
        changed: (c, _, _) => c.Filter());
    public static readonly BindableProperty PlaceholderProperty = Prop<CommandPalette, string>(nameof(Placeholder), "Search commands");

    public IList<CommandItem>? Commands { get => (IList<CommandItem>?)GetValue(CommandsProperty); set => SetValue(CommandsProperty, value); }
    public string Placeholder { get => (string)GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }

    readonly BareEntry _entry = new() { FontFamily = Fonts.MonoRegular, FontSize = Tokens.Text.Body.Size, VerticalOptions = LayoutOptions.Fill, VerticalTextAlignment = TextAlignment.Center, ReturnType = ReturnType.Go };
    readonly Icon _search = new(IconKind.Search, 16, Tokens.Key.InkMuted);
    readonly Box _searchRule = Box.HRule();
    readonly VerticalStackLayout _results = new() { Padding = new Thickness(0, Tokens.Space.S4) };
    readonly ScrollView _scroll = new();
    readonly TextBlock _empty = new(Tokens.Text.Meta, Tokens.Key.InkMuted, "No matches") { Margin = new Thickness(Tokens.Space.S16, Tokens.Space.S12) };
    readonly List<(CommandItem Item, Cell Cell, TextBlock Label, KeyHint? Hint)> _rows = [];
    readonly List<TextBlock> _groups = [];
    int _highlight;

    public CommandPalette()
    {
        var searchRow = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = Tokens.Space.S10, Padding = new Thickness(Tokens.Space.S16, 0), HeightRequest = 52 };
        searchRow.Add(_search, 0);
        searchRow.Add(_entry, 1);
        _entry.TextChanged += (_, _) => Filter();
        _entry.Completed += (_, _) => RunHighlighted();
        SemanticProperties.SetDescription(_entry, Placeholder);

        _scroll.Content = _results;
        KeyInput.Attach(_results, OnListKey);

        var layout = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star)] };
        layout.Add(searchRow, 0, 0);
        layout.Add(_searchRule, 0, 1);
        layout.Add(_scroll, 0, 2);
        Child = layout;
        Opened += (_, _) =>
        {
            Filter();
            if (!Platform.IsTouch || Presentation == DialogPresentation.Panel) _entry.Focus();
        };
        Closed += (_, _) => _entry.Text = "";
    }

    /// <summary>The panel is 520 wide (narrower only when the window is).</summary>
    protected override double PanelWidth(double hostWidth) => Math.Min(520, hostWidth - 2 * Tokens.Space.S16);

    /// <summary>On a phone the palette fills the screen as a sheet.</summary>
    protected override bool FillsSheet => true;

    /// <summary>The search row runs edge to edge and the results scroll on their own.</summary>
    protected override bool FlushBody => true;

    protected override View? InitialFocus() => null;

    protected override bool OnKey(KeyPress key) => OnListKey(key) || base.OnKey(key);

    static bool Matches(CommandItem item, string text) =>
        item.Label.Contains(text, StringComparison.CurrentCultureIgnoreCase)
        || (item.Group?.Contains(text, StringComparison.CurrentCultureIgnoreCase) ?? false)
        || (item.Keywords?.Contains(text, StringComparison.CurrentCultureIgnoreCase) ?? false);

    void Filter()
    {
        _results.Clear();
        _rows.Clear();
        _groups.Clear();
        var p = Palette;
        var text = (_entry.Text ?? "").Trim();
        var matches = (Commands ?? []).Where(c => text.Length == 0 || Matches(c, text)).ToList();
        // Groups keep the order of their first command.
        foreach (var group in matches.GroupBy(c => c.Group ?? ""))
        {
            if (group.Key.Length > 0)
            {
                var heading = new TextBlock(p.IsExtremo ? Tokens.Text.ExLabel : Tokens.Text.Eyebrow, Tokens.Key.InkMuted, group.Key) { Margin = new Thickness(Tokens.Space.S16, Tokens.Space.S12, Tokens.Space.S16, Tokens.Space.S4) };
                SemanticProperties.SetHeadingLevel(heading, SemanticHeadingLevel.Level2);
                _results.Add(heading);
                _groups.Add(heading);
            }
            foreach (var item in group)
            {
                var row = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = Tokens.Space.S12, Padding = new Thickness(Tokens.Space.S16, 0) };
                var label = new TextBlock(p.IsExtremo ? Tokens.Text.ExRowTitle : Tokens.Text.Body, Tokens.Key.Ink, item.Label);
                row.Add(label, 0);
                KeyHint? hint = null;
                if (!string.IsNullOrEmpty(item.Shortcut))
                {
                    hint = new KeyHint(item.Shortcut);
                    row.Add(hint, 1);
                }
                var cell = new Cell(row);
                var index = _rows.Count;
                cell.Styler = _ => StyleRow(index);
                cell.Clicked += (_, _) => Run(item);
                SemanticProperties.SetDescription(cell, item.Shortcut is null ? item.Label : $"{item.Label}, {item.Shortcut}");
                _results.Add(cell);
                _rows.Add((item, cell, label, hint));
            }
        }
        if (_rows.Count == 0) _results.Add(_empty);
        _empty.Type = p.IsExtremo ? Tokens.Text.ExMeta : Tokens.Text.Meta;
        _highlight = _rows.Count > 0 ? 0 : -1;
        for (var i = 0; i < _rows.Count; i++) StyleRow(i);
    }

    void StyleRow(int i)
    {
        if (i < 0 || i >= _rows.Count) return;
        var p = Palette;
        var (_, cell, label, hint) = _rows[i];
        var on = i == _highlight;
        var fg = on ? Tokens.Trait.SelectedFg(p) : Tokens.Key.Ink;
        cell.HeightRequest = Platform.IsTouch ? Tokens.Sizes.Row : 36;
        cell.BackgroundColor = on ? p[Tokens.Trait.SelectedBg(p)] : cell.Hovered ? p.Elevated : Colors.Transparent;
        label.Ink = fg;
        if (hint is not null)
        {
            hint.Ink = on ? fg : Tokens.Key.InkMuted;
            hint.FrameInk = on ? fg : Tokens.Key.Rule;
        }
    }

    void Move(int to)
    {
        if (_rows.Count == 0) return;
        var old = _highlight;
        _highlight = Math.Clamp(to, 0, _rows.Count - 1);
        StyleRow(old);
        StyleRow(_highlight);
        _ = _scroll.ScrollToAsync(_rows[_highlight].Cell, ScrollToPosition.MakeVisible, false);
    }

    bool OnListKey(KeyPress k)
    {
        switch (k.Key)
        {
            case KeyName.Down:
                Move(_highlight + 1);
                return true;
            case KeyName.Up:
                Move(_highlight - 1);
                return true;
            case KeyName.Home:
                Move(0);
                return true;
            case KeyName.End:
                Move(_rows.Count - 1);
                return true;
            case KeyName.Enter:
                RunHighlighted();
                return true;
            case KeyName.Escape:
                Close();
                return true;
        }
        return false;
    }

    void RunHighlighted()
    {
        if (_highlight >= 0 && _highlight < _rows.Count) Run(_rows[_highlight].Item);
    }

    void Run(CommandItem item)
    {
        Close(item);
        item.Invoked();
    }

    protected override void Restyle()
    {
        base.Restyle();
        var p = Palette;
        _entry.Placeholder = Placeholder;
        _entry.TextColor = p.Ink;
        _entry.PlaceholderColor = p.InkFaint;
        _scroll.MaximumHeightRequest = IsSheet ? double.PositiveInfinity : 400;
        if (_rows.Count == 0 && _results.Count == 0) Filter();
        else for (var i = 0; i < _rows.Count; i++) StyleRow(i);
        foreach (var g in _groups) g.Type = p.IsExtremo ? Tokens.Text.ExLabel : Tokens.Text.Eyebrow;
    }
}
