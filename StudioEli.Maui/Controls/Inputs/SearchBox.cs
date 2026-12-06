// Depends on: Controls/Forms.cs (BareEntry), Controls/Inputs/Symbol.cs, Controls/Inputs/IconButton.cs, Controls/Inputs/KeyInput.cs
namespace StudioEli;

/// <summary>
/// SearchBox is a search input (C-04, D24): search icon, the query in Mono, a clear cell once there is text and
/// an optional key hint such as ⌘K. With IsCollapsible it rests as a search IconButton and expands into the box
/// when pressed, collapsing again when emptied and left.
/// </summary>
public class SearchBox : ThemedView
{
    public static readonly BindableProperty TextProperty = Prop<SearchBox, string>(nameof(Text), "", BindingMode.TwoWay,
        changed: (s, _, n) =>
        {
            if (s._entry.Text != n) s._entry.Text = n;
            s.TextChanged?.Invoke(s, n);
        });
    public static readonly BindableProperty PlaceholderProperty = Prop<SearchBox, string>(nameof(Placeholder), "Search");
    public static readonly BindableProperty KeyHintProperty = Prop<SearchBox, string?>(nameof(KeyHint), null);
    public static readonly BindableProperty IsCollapsibleProperty = Prop<SearchBox, bool>(nameof(IsCollapsible), false);
    public static readonly BindableProperty IsExpandedProperty = Prop<SearchBox, bool>(nameof(IsExpanded), false, BindingMode.TwoWay);
    public static readonly BindableProperty DensityProperty = Prop<SearchBox, Density>(nameof(Density), Density.Comfortable);

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public string Placeholder { get => (string)GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }
    /// <summary>A shortcut shown at the end of an empty box in a key cell, such as ⌘K. The app owns the shortcut itself.</summary>
    public string? KeyHint { get => (string?)GetValue(KeyHintProperty); set => SetValue(KeyHintProperty, value); }
    /// <summary>Rests as a search IconButton until pressed.</summary>
    public bool IsCollapsible { get => (bool)GetValue(IsCollapsibleProperty); set => SetValue(IsCollapsibleProperty, value); }
    public bool IsExpanded { get => (bool)GetValue(IsExpandedProperty); set => SetValue(IsExpandedProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }

    /// <summary>Raised on every edit, for live filtering.</summary>
    public event EventHandler<string>? TextChanged;
    /// <summary>Raised on return.</summary>
    public event EventHandler<string>? Submitted;

    readonly Panel _frame = new();
    readonly Icon _icon = new() { Kind = IconKind.Search, Size = 14, VerticalOptions = LayoutOptions.Center };
    readonly BareEntry _entry = new() { FontFamily = Fonts.MonoRegular, VerticalTextAlignment = TextAlignment.Center, ReturnType = ReturnType.Search };
    readonly Cell _clear;
    readonly Symbol _clearMark = new(SymbolKind.Close, 10, Tokens.Key.InkMuted);
    readonly Panel _hint = new() { VerticalOptions = LayoutOptions.Center, Padding = new Thickness(Tokens.Space.S6, 2) };
    readonly TextBlock _hintText = new(Tokens.Text.Meta, Tokens.Key.InkMuted);
    readonly IconButton _collapsed = new(IconKind.Search, "Search") { HorizontalOptions = LayoutOptions.Start };

    static SearchBox() => BareEntry.Configure();

    public SearchBox()
    {
        _clear = new Cell(_clearMark) { WidthRequest = Tokens.Sizes.Touch };
        _clear.Clicked += (_, _) =>
        {
            Text = "";
            _entry.Focus();
        };
        SemanticProperties.SetDescription(_clear, "Clear search");
        _hint.Content = _hintText;
        AutomationProperties.SetIsInAccessibleTree(_hint, false);

        _entry.TextChanged += (_, e) => Text = e.NewTextValue ?? "";
        _entry.Completed += (_, _) => Submitted?.Invoke(this, Text);
        _entry.Focused += (_, _) => Refresh();
        _entry.Unfocused += (_, _) =>
        {
            if (IsCollapsible && string.IsNullOrEmpty(Text)) IsExpanded = false;
            Refresh();
        };
        SemanticProperties.SetDescription(_entry, "Search");

        _collapsed.Clicked += (_, _) =>
        {
            IsExpanded = true;
            Dispatcher.Dispatch(() => _entry.Focus());
        };

        var grid = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)] };
        grid.Add(_icon, 0);
        grid.Add(_entry, 1);
        grid.Add(_hint, 2);
        grid.Add(_clear, 3);
        _frame.Content = grid;
        Content = new Grid { Children = { _frame, _collapsed } };
        Ready();
    }

    public bool FocusControl()
    {
        if (IsCollapsible) IsExpanded = true;
        return _entry.Focus();
    }

    protected override void Restyle()
    {
        var p = Palette;
        var open = !IsCollapsible || IsExpanded;
        _frame.IsVisible = open;
        _collapsed.IsVisible = !open;
        _collapsed.Size = Density == Density.Compact ? 30 : 34;
        _collapsed.IsEnabled = IsEnabled;

        var height = Density == Density.Compact ? Tokens.Dens.ControlCompact : p.IsExtremo ? Tokens.Sizes.Button : Tokens.Dens.ControlComfortable;
        var focused = _entry.IsFocused;
        var empty = string.IsNullOrEmpty(Text);
        _frame.HeightRequest = height;
        var weight = focused ? 2 : Tokens.Stroke.Hairline;
        _frame.StrokeThickness = weight;
        _frame.Padding = new Thickness(2 - weight);
        _frame.FillInk = p.IsExtremo && IsEnabled ? Tokens.Key.Surface : null;
        _frame.StrokeInk = !IsEnabled ? Tokens.Key.Rule : focused ? Tokens.Key.AccentText : Tokens.Key.Line;

        var pad = p.IsExtremo ? 13 : Tokens.Space.S12;
        _icon.Margin = new Thickness(pad, 0, Tokens.Space.S10, 0);
        _icon.Ink = focused ? Tokens.Key.AccentText : Tokens.Key.InkMuted;
        _entry.Placeholder = Placeholder;
        _entry.PlaceholderColor = p.InkFaint;
        _entry.TextColor = p[IsEnabled ? Tokens.Key.Ink : Tokens.Key.InkFaint];
        _entry.FontSize = p.IsExtremo ? Tokens.Text.ExBody.Size + 1 : Tokens.Text.Body.Size;
        _entry.IsEnabled = IsEnabled;
        _entry.Margin = new Thickness(0, 0, empty ? Tokens.Space.S8 : 0, 0);

        _clear.IsVisible = !empty && IsEnabled;
        _hint.IsVisible = empty && !focused && !string.IsNullOrEmpty(KeyHint) && !Platform.IsTouch;
        _hint.StrokeInk = Tokens.Key.Rule;
        _hint.Margin = new Thickness(0, 0, pad, 0);
        _hintText.Text = KeyHint;
        _hintText.Type = p.IsExtremo ? Tokens.Text.ExMeta : Tokens.Text.Meta;
    }
}
