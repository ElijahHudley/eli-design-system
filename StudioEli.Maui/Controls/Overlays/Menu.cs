// Depends on: Controls/Overlays/Popover.cs, Controls/Overlays/OverlayHost.cs, Controls/Overlays/Tooltip.cs (KeyHint), Controls/Inputs/KeyInput.cs
using System.Windows.Input;

namespace StudioEli;

/// <summary>One row of a Menu: a verb, an optional shortcut, and what it runs.</summary>
public sealed record MenuAction(string Label)
{
    /// <summary>Shown as a KeyHint at the trailing edge, such as ⌘D.</summary>
    public string? Shortcut { get; init; }
    public Action? Invoked { get; init; }
    public ICommand? Command { get; init; }
    public object? CommandParameter { get; init; }
    /// <summary>Set in the error text colour. Use for delete and remove.</summary>
    public bool IsDestructive { get; init; }
    public bool IsEnabled { get; init; } = true;
    public bool IsSeparator { get; private init; }

    /// <summary>A 1 px rule between groups of rows.</summary>
    public static MenuAction Separator() => new("") { IsSeparator = true, IsEnabled = false };

    internal void Run()
    {
        Invoked?.Invoke();
        if (Command?.CanExecute(CommandParameter) == true) Command.Execute(CommandParameter);
    }
}

/// <summary>
/// Menu lists actions in a Popover (K25, C-10). Focus moves into the menu: arrows move, Enter or Space runs,
/// Esc closes. The Extremo variant adds a header (title, meta, code) and numbered rows.
/// </summary>
public class Menu : BindableObject
{
    public static readonly BindableProperty ItemsProperty = BindableProperty.Create(nameof(Items), typeof(IList<MenuAction>), typeof(Menu));
    public static readonly BindableProperty AnchorProperty = BindableProperty.Create(nameof(Anchor), typeof(View), typeof(Menu));
    public static readonly BindableProperty PlacementProperty = BindableProperty.Create(nameof(Placement), typeof(Placement), typeof(Menu), Placement.Bottom);
    public static readonly BindableProperty IsOpenProperty = BindableProperty.Create(nameof(IsOpen), typeof(bool), typeof(Menu), false, BindingMode.TwoWay,
        propertyChanged: (b, _, n) => ((Menu)b).Toggle((bool)n));
    public static readonly BindableProperty HeaderTitleProperty = BindableProperty.Create(nameof(HeaderTitle), typeof(string), typeof(Menu));
    public static readonly BindableProperty HeaderMetaProperty = BindableProperty.Create(nameof(HeaderMeta), typeof(string), typeof(Menu));
    public static readonly BindableProperty HeaderCodeProperty = BindableProperty.Create(nameof(HeaderCode), typeof(string), typeof(Menu));
    public static readonly BindableProperty IsNumberedProperty = BindableProperty.Create(nameof(IsNumbered), typeof(bool), typeof(Menu), false);
    public static readonly BindableProperty DensityProperty = BindableProperty.Create(nameof(Density), typeof(Density), typeof(Menu),
        Platform.IsTouch ? Density.Comfortable : Density.Compact);

    public IList<MenuAction>? Items { get => (IList<MenuAction>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public View? Anchor { get => (View?)GetValue(AnchorProperty); set => SetValue(AnchorProperty, value); }
    public Placement Placement { get => (Placement)GetValue(PlacementProperty); set => SetValue(PlacementProperty, value); }
    public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    /// <summary>Header title, such as the track the menu acts on (Extremo context menu).</summary>
    public string? HeaderTitle { get => (string?)GetValue(HeaderTitleProperty); set => SetValue(HeaderTitleProperty, value); }
    public string? HeaderMeta { get => (string?)GetValue(HeaderMetaProperty); set => SetValue(HeaderMetaProperty, value); }
    /// <summary>Entity code in the header, such as T-103. Hidden from assistive tech.</summary>
    public string? HeaderCode { get => (string?)GetValue(HeaderCodeProperty); set => SetValue(HeaderCodeProperty, value); }
    /// <summary>Numbers the rows 01, 02… in square hot badges (ink outside Extremo).</summary>
    public bool IsNumbered { get => (bool)GetValue(IsNumberedProperty); set => SetValue(IsNumberedProperty, value); }
    /// <summary>Row height: comfortable 44 on touch, compact 28 with a pointer.</summary>
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }

    public event EventHandler<MenuAction>? ItemInvoked;
    public event EventHandler? Opened;
    public event EventHandler? Closed;
    /// <summary>Left or Right was pressed inside the open menu: -1 or +1. Menubar moves to the next menu.</summary>
    public event EventHandler<int>? Sideways;

    readonly Popover _popover = new() { IsLightDismiss = true };
    MenuList? _list;

    public Menu()
    {
        _popover.Closed += (_, _) =>
        {
            IsOpen = false;
            Closed?.Invoke(this, EventArgs.Empty);
        };
        _popover.Opened += (_, _) =>
        {
            Opened?.Invoke(this, EventArgs.Empty);
            var list = _list;
            list?.Dispatcher.Dispatch(() => list.TakeFocus());
        };
    }

    /// <summary>Opens the menu against <paramref name="anchor"/>.</summary>
    public void Open(View anchor)
    {
        Anchor = anchor;
        IsOpen = true;
    }

    void Toggle(bool open)
    {
        if (open)
        {
            _list = new MenuList(this);
            _popover.Content = _list;
            _popover.Anchor = Anchor;
            _popover.Placement = Placement;
            _popover.IsOpen = true;
            if (!_popover.IsOpen) IsOpen = false;
        }
        else if (_popover.IsOpen)
        {
            _popover.IsOpen = false;
            if (Anchor is { } anchor && KeyInput.LastInputWasKeyboard) KeyInput.Focus(anchor);
        }
    }

    internal void Invoke(MenuAction action)
    {
        IsOpen = false;
        action.Run();
        ItemInvoked?.Invoke(this, action);
    }

    internal void RaiseSideways(int direction) => Sideways?.Invoke(this, direction);

    /// <summary>The rows inside the popover. Holds keyboard focus while the menu is open.</summary>
    sealed class MenuList : ThemedView, IThemed
    {
        readonly Menu _menu;
        readonly List<(MenuAction Action, Cell Cell, TextBlock Label, KeyHint? Hint, Box? Badge, TextBlock? Number)> _rows = [];
        readonly VerticalStackLayout _stack = new();
        readonly VerticalStackLayout _header = new() { Padding = new Thickness(Tokens.Space.S12, Tokens.Space.S10), Spacing = Tokens.Space.S2 };
        int _highlight = -1;

        public MenuList(Menu menu)
        {
            _menu = menu;
            MinimumWidthRequest = 200;
            MaximumWidthRequest = 320;
            Content = new ScrollView { Content = new VerticalStackLayout { Children = { _header, _stack } } };
            KeyInput.Attach(this, OnKey);
            Ready();
        }

        // Row type depends on the family, so a theme change rebuilds the rows.
        void IThemed.ApplyTheme(Palette palette) => Refresh(structure: true);

        public void TakeFocus()
        {
            if (KeyInput.LastInputWasKeyboard) Move(+1, from: -1);
            KeyInput.Focus(this);
        }

        protected override void Rebuild()
        {
            _stack.Clear();
            _rows.Clear();
            _header.Clear();
            var p = Palette;

            if (!string.IsNullOrEmpty(_menu.HeaderTitle))
            {
                var title = new TextBlock(p.IsExtremo ? Tokens.Text.ExCardTitle : Tokens.Text.Body, Tokens.Key.Ink, _menu.HeaderTitle);
                var meta = new TextBlock(p.IsExtremo ? Tokens.Text.ExMeta : Tokens.Text.Meta, Tokens.Key.InkMuted, _menu.HeaderMeta) { IsVisible = !string.IsNullOrEmpty(_menu.HeaderMeta) };
                var code = new TextBlock(p.IsExtremo ? Tokens.Text.ExMeta : Tokens.Text.Meta, Tokens.Key.InkFaint, _menu.HeaderCode) { IsVisible = !string.IsNullOrEmpty(_menu.HeaderCode) };
                AutomationProperties.SetIsInAccessibleTree(code, false);
                _header.Add(title);
                _header.Add(meta);
                _header.Add(code);
                _header.Add(new Box(Tokens.Key.Rule) { HeightRequest = Tokens.Stroke.Hairline, Margin = new Thickness(-Tokens.Space.S12, Tokens.Space.S8, -Tokens.Space.S12, -Tokens.Space.S10) });
            }
            _header.IsVisible = _header.Count > 0;

            var number = 0;
            foreach (var action in _menu.Items ?? [])
            {
                if (action.IsSeparator)
                {
                    _stack.Add(new Box(Tokens.Key.RuleFaint) { HeightRequest = Tokens.Stroke.Hairline, Margin = new Thickness(0, Tokens.Space.S4) });
                    continue;
                }
                number++;
                var row = new Grid
                {
                    ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
                    ColumnSpacing = Tokens.Space.S10,
                    Padding = new Thickness(Tokens.Space.S12, 0),
                };
                Box? badge = null;
                TextBlock? numeral = null;
                if (_menu.IsNumbered)
                {
                    badge = new Box { WidthRequest = 20, HeightRequest = 16, VerticalOptions = LayoutOptions.Center };
                    numeral = new TextBlock(Tokens.Text.ExLabel.Tracked(0), Tokens.Key.Bg, number.ToString("00", System.Globalization.CultureInfo.InvariantCulture)) { HorizontalTextAlignment = TextAlignment.Center, HorizontalOptions = LayoutOptions.Center };
                    AutomationProperties.SetIsInAccessibleTree(numeral, false);
                    row.Add(new Grid { VerticalOptions = LayoutOptions.Center, Children = { badge, numeral } }, 0);
                }
                var label = new TextBlock(p.IsExtremo ? Tokens.Text.ExRowTitle : Tokens.Text.Body, Tokens.Key.Ink, action.Label);
                row.Add(label, 1);
                KeyHint? hint = null;
                if (!string.IsNullOrEmpty(action.Shortcut))
                {
                    hint = new KeyHint(action.Shortcut);
                    row.Add(hint, 2);
                }
                var cell = new Cell(row) { IsEnabled = action.IsEnabled };
                var index = _rows.Count;
                cell.Styler = _ => StyleRow(index);
                cell.Clicked += (_, _) => _menu.Invoke(action);
                SemanticProperties.SetDescription(cell, action.Shortcut is null ? action.Label : $"{action.Label}, {action.Shortcut}");
                _stack.Add(cell);
                _rows.Add((action, cell, label, hint, badge, numeral));
            }
        }

        protected override void Restyle()
        {
            for (var i = 0; i < _rows.Count; i++) StyleRow(i);
        }

        void StyleRow(int i)
        {
            if (i >= _rows.Count) return;
            var p = Palette;
            var (action, cell, label, hint, badge, number) = _rows[i];
            var on = action.IsEnabled && (i == _highlight || cell.Hovered);
            var fg = !action.IsEnabled ? Tokens.Key.InkFaint : on ? Tokens.Trait.SelectedFg(p) : action.IsDestructive ? Tokens.Key.StatusErrorText : Tokens.Key.Ink;
            cell.HeightRequest = _menu.Density == Density.Compact ? Tokens.Dens.RowCompact : Tokens.Sizes.Row;
            cell.BackgroundColor = on ? p[Tokens.Trait.SelectedBg(p)] : Colors.Transparent;
            label.Ink = fg;
            if (hint is not null)
            {
                hint.Ink = on ? fg : Tokens.Key.InkMuted;
                hint.FrameInk = on ? fg : Tokens.Key.Rule;
            }
            if (badge is not null) badge.Ink = p.IsExtremo ? Tokens.Key.Hot : Tokens.Key.Ink;
            if (number is not null) number.Ink = Tokens.Key.Bg;
        }

        void Move(int step, int? from = null)
        {
            if (_rows.Count == 0) return;
            var i = from ?? _highlight;
            for (var n = 0; n < _rows.Count; n++)
            {
                i = (i + step + _rows.Count) % _rows.Count;
                if (_rows[i].Action.IsEnabled) break;
            }
            var old = _highlight;
            _highlight = i;
            if (old >= 0) StyleRow(old);
            StyleRow(i);
            if (Content is ScrollView scroll) _ = scroll.ScrollToAsync(_rows[i].Cell, ScrollToPosition.MakeVisible, false);
        }

        bool OnKey(KeyPress k)
        {
            switch (k.Key)
            {
                case KeyName.Down:
                    Move(+1);
                    return true;
                case KeyName.Up:
                    Move(-1, _highlight < 0 ? 0 : null);
                    return true;
                case KeyName.Home:
                    Move(+1, -1);
                    return true;
                case KeyName.End:
                    Move(-1, 0);
                    return true;
                case KeyName.Enter or KeyName.Space:
                    if (_highlight >= 0 && _rows[_highlight].Action.IsEnabled) _menu.Invoke(_rows[_highlight].Action);
                    return true;
                case KeyName.Escape or KeyName.Tab:
                    _menu.IsOpen = false;
                    return true;
                case KeyName.Left or KeyName.Right:
                    _menu.RaiseSideways(k.Key == KeyName.Right ? 1 : -1);
                    return true;
            }
            return false;
        }
    }
}

/// <summary>
/// ContextMenu opens a Menu on a view by secondary click and by long press on touch (K25).
/// <code>ContextMenu.SetMenu(row, new Menu { Items = … });</code>
/// </summary>
public static class ContextMenu
{
    public static readonly BindableProperty MenuProperty = BindableProperty.CreateAttached(
        "Menu", typeof(Menu), typeof(ContextMenu), null, propertyChanged: (b, o, n) => Hook((View)b, o is null));

    public static Menu? GetMenu(BindableObject view) => (Menu?)view.GetValue(MenuProperty);
    public static void SetMenu(BindableObject view, Menu? value) => view.SetValue(MenuProperty, value);

    static void Hook(View view, bool first)
    {
        if (!first) return;
        var secondary = new TapGestureRecognizer { Buttons = ButtonsMask.Secondary };
        secondary.Tapped += (_, _) => Open(view);
        view.GestureRecognizers.Add(secondary);

        var longPress = new LongPressGestureRecognizer();
        longPress.LongPressed += (_, _) => Open(view);
        view.GestureRecognizers.Add(longPress);
    }

    /// <summary>Opens the attached menu, as the keyboard menu key would.</summary>
    public static void Open(View view)
    {
        if (GetMenu(view) is not { } menu) return;
        menu.Open(view);
    }
}
