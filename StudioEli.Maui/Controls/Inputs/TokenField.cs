// Depends on: Controls/Forms.cs (BareEntry), Controls/Layout/Stack.cs (Inline), Controls/Overlays/Popover.cs, Controls/Inputs/Symbol.cs, Controls/Forms/IFormValueControl.cs
using System.Text;

namespace StudioEli;

/// <summary>One part of a token template: literal text, or a token name without its braces.</summary>
public readonly record struct TemplatePart(bool IsToken, string Text);

/// <summary>
/// TokenField edits a naming template such as {artist} - {title} (D06): tokens show as accent-dim chips, literal
/// text as Mono, a "+ TOKEN" cell inserts from Available, and an EXAMPLE line renders the template with Samples.
/// Pressing the template switches to the raw text for typing literals; leaving it parses again.
/// </summary>
public class TokenField : ThemedView, IFormValueControl
{
    public static readonly BindableProperty TemplateProperty = Prop<TokenField, string>(nameof(Template), "", BindingMode.TwoWay,
        changed: (t, _, n) =>
        {
            if (t._raw.Text != n) t._raw.Text = n;
            t.TemplateChanged?.Invoke(t, n);
            t.FormValueChanged?.Invoke(t, EventArgs.Empty);
        }, structure: true);
    public static readonly BindableProperty AvailableProperty = Prop<TokenField, IList<string>?>(nameof(Available), null, structure: true);
    public static readonly BindableProperty SamplesProperty = Prop<TokenField, IDictionary<string, string>?>(nameof(Samples), null);
    public static readonly BindableProperty LabelProperty = Prop<TokenField, string>(nameof(Label), "");
    public static readonly BindableProperty IsInvalidProperty = Prop<TokenField, bool>(nameof(IsInvalid), false);

    /// <summary>The template, tokens in braces.</summary>
    public string Template { get => (string)GetValue(TemplateProperty); set => SetValue(TemplateProperty, value); }
    /// <summary>Token names offered by + TOKEN, without braces.</summary>
    public IList<string>? Available { get => (IList<string>?)GetValue(AvailableProperty); set => SetValue(AvailableProperty, value); }
    /// <summary>A value per token for the EXAMPLE line. No samples, no line.</summary>
    public IDictionary<string, string>? Samples { get => (IDictionary<string, string>?)GetValue(SamplesProperty); set => SetValue(SamplesProperty, value); }
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public bool IsInvalid { get => (bool)GetValue(IsInvalidProperty); set => SetValue(IsInvalidProperty, value); }

    public event EventHandler<string>? TemplateChanged;
    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    readonly TextBlock _label = new(Tokens.Text.Label, Tokens.Key.InkMuted);
    readonly Panel _frame = new();
    readonly Inline _parts = new(Tokens.Space.S4) { RowGap = Tokens.Space.S6, Padding = new Thickness(Tokens.Space.S12, Tokens.Space.S8) };
    readonly Cell _partsCell;
    readonly BareEntry _raw = new() { FontFamily = Fonts.MonoRegular, VerticalTextAlignment = TextAlignment.Center, IsVisible = false };
    readonly Cell _add;
    readonly TextBlock _addLabel = new(Tokens.Text.ExButton, Tokens.Key.AccentText, "+ TOKEN") { HorizontalTextAlignment = TextAlignment.Center };
    readonly Popover _picker = new() { Placement = Placement.Bottom };
    readonly VerticalStackLayout _pickerList = new();
    readonly Grid _example = new() { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = Tokens.Space.S12 };
    readonly TextBlock _exampleKey = new(Tokens.Text.Label, Tokens.Key.InkFaint, "EXAMPLE");
    readonly TextBlock _exampleValue = new(Tokens.Text.Body, Tokens.Key.Ink) { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    bool _editing;

    static TokenField() => BareEntry.Configure();

    public TokenField()
    {
        _partsCell = new Cell(_parts);
        _partsCell.Clicked += (_, _) => Edit(true);
        SemanticProperties.SetHint(_partsCell, "Edit template");

        _raw.Unfocused += (_, _) =>
        {
            Edit(false);
            FormBlurred?.Invoke(this, EventArgs.Empty);
        };
        _raw.Completed += (_, _) => Edit(false);
        _raw.TextChanged += (_, e) => Template = e.NewTextValue ?? "";

        var addGrid = new Grid { WidthRequest = 96 };
        addGrid.Add(_addLabel);
        var addRule = Box.VRule();
        addRule.HorizontalOptions = LayoutOptions.Start;
        addGrid.Add(addRule);
        _add = new Cell(addGrid);
        _add.Clicked += (_, _) => _picker.IsOpen = !_picker.IsOpen;
        SemanticProperties.SetDescription(_add, "Add token");

        var inner = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)] };
        inner.Add(new Grid { Children = { _partsCell, _raw } }, 0);
        inner.Add(_add, 1);
        _frame.Content = inner;
        _picker.Anchor = _add;
        _picker.Content = new ScrollView { Content = _pickerList, MaximumHeightRequest = 280 };

        _example.Add(_exampleKey, 0);
        _example.Add(_exampleValue, 1);
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { _label, _frame, _example } };
        Ready();
    }

    object? IFormValueControl.FormValue { get => Template; set => Template = value as string ?? ""; }

    public bool FocusControl()
    {
        Edit(true);
        return true;
    }

    /// <summary>Splits a template into literal and token parts. An unclosed brace is literal text.</summary>
    public static IReadOnlyList<TemplatePart> Parse(string? template)
    {
        var parts = new List<TemplatePart>();
        if (string.IsNullOrEmpty(template)) return parts;
        var literal = new StringBuilder();
        var i = 0;
        while (i < template.Length)
        {
            var close = template[i] == '{' ? template.IndexOf('}', i + 1) : -1;
            if (close > i + 1)
            {
                if (literal.Length > 0) parts.Add(new(false, literal.ToString()));
                literal.Clear();
                parts.Add(new(true, template[(i + 1)..close]));
                i = close + 1;
            }
            else literal.Append(template[i++]);
        }
        if (literal.Length > 0) parts.Add(new(false, literal.ToString()));
        return parts;
    }

    /// <summary>The template with each token replaced by its sample, or by the token in braces when there is none.</summary>
    public static string Render(string? template, IDictionary<string, string>? samples) =>
        string.Concat(Parse(template).Select(p => !p.IsToken ? p.Text : samples is not null && samples.TryGetValue(p.Text, out var v) ? v : $"{{{p.Text}}}"));

    void Edit(bool on)
    {
        if (_editing == on) return;
        _editing = on;
        _raw.IsVisible = on;
        _partsCell.IsVisible = !on;
        if (on) Dispatcher.Dispatch(() => _raw.Focus());
        else Rebuild();
        Refresh();
    }

    void Insert(string token)
    {
        _picker.IsOpen = false;
        Template += $"{{{token}}}";
    }

    void RemoveAt(int index)
    {
        var parts = Parse(Template).ToList();
        parts.RemoveAt(index);
        Template = string.Concat(parts.Select(p => p.IsToken ? $"{{{p.Text}}}" : p.Text));
    }

    protected override void Rebuild()
    {
        if (_editing) return;
        _parts.Clear();
        var parts = Parse(Template);
        for (var i = 0; i < parts.Count; i++)
        {
            var part = parts[i];
            if (!part.IsToken)
            {
                _parts.Add(new TextBlock(Tokens.Text.Body, Tokens.Key.Ink, part.Text));
                continue;
            }
            var index = i;
            var remove = new Cell(new Symbol(SymbolKind.Close, 8, Tokens.Key.AccentText)) { WidthRequest = 20 };
            remove.Clicked += (_, _) => RemoveAt(index);
            SemanticProperties.SetDescription(remove, $"Remove {part.Text}");
            var chip = new Panel
            {
                FillInk = Tokens.Key.AccentDim,
                StrokeInk = null,
                Padding = new Thickness(Tokens.Space.S6, 0, 0, 0),
                HeightRequest = 22,
                Content = new HorizontalStackLayout
                {
                    Children = { new TextBlock(Tokens.Text.Label.Tracked(.06), Tokens.Key.AccentText, part.Text.ToUpperInvariant()) { VerticalOptions = LayoutOptions.Center }, remove },
                },
            };
            _parts.Add(chip);
        }
        if (parts.Count == 0) _parts.Add(new TextBlock(Tokens.Text.Body, Tokens.Key.InkFaint, " "));

        _pickerList.Clear();
        foreach (var token in Available ?? [])
        {
            var name = token;
            var row = new Cell(new TextBlock(Tokens.Text.Label, Tokens.Key.Ink, $"{{{name}}}") { Margin = new Thickness(Tokens.Space.S12, 0), VerticalOptions = LayoutOptions.Center })
            {
                HeightRequest = Platform.IsTouch ? Tokens.Sizes.Touch : 32,
                MinimumWidthRequest = 160,
            };
            row.Clicked += (_, _) => Insert(name);
            _pickerList.Add(row);
        }
    }

    protected override void Restyle()
    {
        var p = Palette;
        _label.Text = Label;
        _label.IsVisible = !string.IsNullOrEmpty(Label);
        _label.Type = Tokens.Trait.FieldLabel(p);
        _label.Ink = Tokens.Trait.FieldLabelInk(p);
        _exampleKey.Type = Tokens.Trait.FieldLabel(p);

        var weight = _editing ? 2 : Tokens.Stroke.Hairline;
        _frame.StrokeThickness = weight;
        _frame.Padding = new Thickness(2 - weight);
        _frame.MinimumHeightRequest = p.IsExtremo ? Tokens.Sizes.Button : Tokens.Dens.ControlComfortable;
        _frame.FillInk = p.IsExtremo && IsEnabled ? Tokens.Key.Surface : null;
        _frame.StrokeInk = !IsEnabled ? Tokens.Key.Rule : IsInvalid ? Tokens.Trait.ErrorBorder(p) : _editing ? Tokens.Key.AccentText : Tokens.Key.Line;
        _raw.TextColor = p.Ink;
        _raw.FontSize = Tokens.Text.Body.Size;
        _raw.Margin = new Thickness(Tokens.Space.S12, 0);
        _add.IsVisible = (Available?.Count ?? 0) > 0 && IsEnabled;
        _partsCell.IsEnabled = _raw.IsEnabled = IsEnabled;

        _example.IsVisible = Samples is { Count: > 0 } && !string.IsNullOrEmpty(Template);
        _exampleValue.Text = Render(Template, Samples);
        _exampleValue.Type = p.IsExtremo ? Tokens.Text.ExBody : Tokens.Text.Body;
        SemanticProperties.SetDescription(_partsCell, $"{Label}, {Template}");
    }
}
