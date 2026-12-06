// Depends on: Controls/Overlays/Menu.cs, Controls/Overlays/Popover.cs, Controls/Overlays/OverlayHost.cs, Controls/Inputs/KeyInput.cs
namespace StudioEli;

/// <summary>One menu of a Menubar: the trigger word and its rows.</summary>
public sealed record MenubarMenu(string Title, IList<MenuAction> Items);

/// <summary>
/// Menubar is the in-window menu row of a desktop app (04b): Mono 11 UPPERCASE triggers, the open one in the
/// selected-bg trait, each opening a Menu. Left / Right move across, Down or Enter opens; inside an open menu
/// Left / Right move to the neighbouring menu.
/// </summary>
public class Menubar : ThemedView
{
    public static readonly BindableProperty MenusProperty = Prop<Menubar, IList<MenubarMenu>?>(nameof(Menus), null, structure: true);

    public IList<MenubarMenu>? Menus { get => (IList<MenubarMenu>?)GetValue(MenusProperty); set => SetValue(MenusProperty, value); }

    readonly HorizontalStackLayout _row = new();
    readonly List<(Cell Cell, TextBlock Label)> _triggers = [];
    readonly Menu _menu = new() { Density = Density.Compact };
    readonly FocusRing _ring = new() { IsInside = true };
    int _open = -1, _focus;

    public Menubar()
    {
        _menu.Closed += (_, _) =>
        {
            _open = -1;
            Refresh();
            if (KeyInput.LastInputWasKeyboard) KeyInput.Focus(this);
        };
        _menu.Sideways += (_, d) => OpenAt(Wrap(_open + d));
        var edge = Box.HRule();
        Content = new Grid { Children = { _row, edge, _ring } };
        KeyInput.Attach(this, OnKey, _ring.Update);
        Ready();
    }

    int Wrap(int i) => _triggers.Count == 0 ? -1 : (i % _triggers.Count + _triggers.Count) % _triggers.Count;

    protected override void Rebuild()
    {
        _row.Clear();
        _triggers.Clear();
        var menus = Menus ?? [];
        for (var i = 0; i < menus.Count; i++)
        {
            var index = i;
            var label = new TextBlock(Tokens.Text.Label, Tokens.Key.Ink, menus[i].Title) { Margin = new Thickness(Tokens.Space.S12, 0) };
            var cell = new Cell(label) { HeightRequest = Tokens.Dens.ButtonCompact };
            cell.Clicked += (_, _) =>
            {
                KeyInput.PointerUsed();
                if (_open == index) _menu.IsOpen = false;
                else OpenAt(index);
            };
            cell.Styler = _ => StyleTrigger(index);
            SemanticProperties.SetDescription(cell, menus[i].Title);
            _row.Add(cell);
            _triggers.Add((cell, label));
        }
    }

    void OpenAt(int index)
    {
        if (index < 0 || Menus is not { } menus || index >= menus.Count) return;
        if (_open >= 0) _menu.IsOpen = false;
        _open = _focus = index;
        _menu.Items = menus[index].Items;
        _menu.Open(_triggers[index].Cell);
        Refresh();
    }

    bool OnKey(KeyPress k)
    {
        switch (k.Key)
        {
            case KeyName.Left or KeyName.Right:
                _focus = Wrap(_focus + (k.Key == KeyName.Right ? 1 : -1));
                Refresh();
                return true;
            case KeyName.Down or KeyName.Enter or KeyName.Space:
                OpenAt(_focus);
                return true;
            case KeyName.Home:
                _focus = 0;
                Refresh();
                return true;
            case KeyName.End:
                _focus = _triggers.Count - 1;
                Refresh();
                return true;
        }
        return false;
    }

    void StyleTrigger(int i)
    {
        if (i >= _triggers.Count) return;
        var p = Palette;
        var (cell, label) = _triggers[i];
        var open = i == _open;
        var focused = i == _focus && KeyInput.HasFocus(this) && KeyInput.LastInputWasKeyboard;
        cell.BackgroundColor = open ? p[Tokens.Trait.SelectedBg(p)] : cell.Hovered || focused ? p.Elevated : Colors.Transparent;
        label.Type = p.IsExtremo ? Tokens.Text.ExLabel : Tokens.Text.Label;
        label.Ink = open ? Tokens.Trait.SelectedFg(p) : IsEnabled ? Tokens.Key.Ink : Tokens.Key.InkFaint;
        SemanticProperties.SetHint(cell, open ? "Expanded" : "");
    }

    protected override void Restyle()
    {
        for (var i = 0; i < _triggers.Count; i++) StyleTrigger(i);
    }
}
