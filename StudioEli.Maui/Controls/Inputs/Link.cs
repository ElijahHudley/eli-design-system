// Depends on: Controls/Inputs/KeyInput.cs, Controls/Inputs/Symbol.cs
using System.Windows.Input;

namespace StudioEli;

/// <summary>
/// Link navigates (prefab §5): accent-text, underlined on hover and keyboard focus only, with an optional
/// trailing chevron. Tracked links read UPPERCASE in the button tracking, such as SIGN IN.
/// </summary>
public class Link : Pressable
{
    public static readonly BindableProperty TextProperty = Prop<Link, string>(nameof(Text), "");
    public static readonly BindableProperty HasArrowProperty = Prop<Link, bool>(nameof(HasArrow), false);
    public static readonly BindableProperty IsTrackedProperty = Prop<Link, bool>(nameof(IsTracked), false);

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    /// <summary>Adds a trailing chevron.</summary>
    public bool HasArrow { get => (bool)GetValue(HasArrowProperty); set => SetValue(HasArrowProperty, value); }
    /// <summary>UPPERCASE in Mono 700 with button tracking, for links that act as actions.</summary>
    public bool IsTracked { get => (bool)GetValue(IsTrackedProperty); set => SetValue(IsTrackedProperty, value); }

    readonly TextBlock _label = new(Tokens.Text.Body, Tokens.Key.AccentText);
    readonly Symbol _arrow = new(SymbolKind.ChevronRight, 10, Tokens.Key.AccentText) { IsVisible = false };
    readonly FocusRing _ring = new();
    bool _focused;

    public Link()
    {
        var row = new HorizontalStackLayout { Spacing = Tokens.Space.S6, Children = { _label, _arrow } };
        Content = new Grid { Children = { row, _ring } };
        HorizontalOptions = LayoutOptions.Start;
        TouchTarget();
        KeyInput.AddPointerReset(this);
        KeyInput.Attach(this, k =>
        {
            if (k.Key is not (KeyName.Enter or KeyName.Space)) return false;
            KeyInput.Activate(this);
            return true;
        }, f =>
        {
            _focused = f && KeyInput.LastInputWasKeyboard;
            _ring.Update(f);
            Refresh();
        });
        Ready();
    }

    public Link(string text, ICommand? command = null) : this()
    {
        Text = text;
        Command = command;
    }

    protected override void Restyle()
    {
        var p = Palette;
        _label.Text = Text;
        _label.Type = IsTracked ? (p.IsExtremo ? Tokens.Text.ExButton : Tokens.Text.Button) : p.IsExtremo ? Tokens.Text.ExBody : Tokens.Text.Body;
        _label.LineHeight = -1;
        _label.Ink = _arrow.Ink = IsEnabled ? Tokens.Key.AccentText : Tokens.Key.InkFaint;
        _label.TextDecorations = IsEnabled && (IsHovered || _focused) ? TextDecorations.Underline : TextDecorations.None;
        _arrow.IsVisible = HasArrow;
        SemanticProperties.SetDescription(this, Text);
        SemanticProperties.SetHint(this, "Link");
    }
}
