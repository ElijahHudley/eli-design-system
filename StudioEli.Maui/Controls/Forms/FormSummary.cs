// Depends on: Controls/Forms/Form.cs, Controls/Forms/FormField.cs, Controls/Inputs/KeyInput.cs
namespace StudioEli;

/// <summary>
/// FormSummary lists what stops a submit (shared/07): a count line, then one row per invalid field that moves focus
/// to it, then server errors that belong to no field. Hidden until a submit fails; announced when it appears.
/// Place it at the top of the form.
/// </summary>
public class FormSummary : ThemedView
{
    public static readonly BindableProperty CountFormatProperty = Prop<FormSummary, string>(nameof(CountFormat), "{0} fields need attention");

    /// <summary>The count line; {0} is the number of fields. Set UPPERCASE by its style.</summary>
    public string CountFormat { get => (string)GetValue(CountFormatProperty); set => SetValue(CountFormatProperty, value); }

    readonly TextBlock _count = new(Tokens.Text.Section, Tokens.Key.StatusErrorText);
    readonly VerticalStackLayout _rows = new();
    readonly Box _edge = new(Tokens.Key.StatusError) { WidthRequest = Tokens.Stroke.Indicator, HorizontalOptions = LayoutOptions.Start };
    readonly Panel _frame = new() { StrokeInk = Tokens.Key.Rule };
    readonly FocusRing _ring = new();
    Form? _form;
    string _spoken = "";

    public FormSummary()
    {
        IsVisible = false;
        var body = new VerticalStackLayout
        {
            Spacing = Tokens.Space.S8,
            Padding = new Thickness(Tokens.Space.S16 + Tokens.Stroke.Indicator, Tokens.Space.S12, Tokens.Space.S16, Tokens.Space.S12),
            Children = { _count, _rows },
        };
        _frame.Content = new Grid { Children = { body, _edge } };
        Content = new Grid { Children = { _frame, _ring } };
        KeyInput.Attach(this, _ => false, _ring.Update);
        Loaded += (_, _) =>
        {
            _form = Form.Of(this);
            if (_form is not null) _form.Summary = this;
        };
        Unloaded += (_, _) =>
        {
            if (_form?.Summary == this) _form.Summary = null;
            _form = null;
        };
        Ready();
    }

    /// <summary>Rebuilds the rows from the form's current errors. Hidden when there are none.</summary>
    internal void Update(Form form)
    {
        _rows.Clear();
        var invalid = form.Ordered().Where(f => f.Error is not null).ToList();
        foreach (var field in invalid)
        {
            var target = field;
            var label = new TextBlock(Tokens.Text.Body, Tokens.Key.Ink, string.IsNullOrEmpty(field.Label) ? field.Name : field.Label);
            var error = new TextBlock(Tokens.Text.Meta, Tokens.Key.StatusErrorText, field.Error);
            var row = new Cell(new HorizontalStackLayout { Spacing = Tokens.Space.S12, Children = { label, error } }, c =>
            {
                label.TextDecorations = c.Hovered ? TextDecorations.Underline : TextDecorations.None;
            })
            { MinimumHeightRequest = Platform.IsTouch ? Tokens.Sizes.Touch : Tokens.Dens.RowCompact };
            row.Clicked += (_, _) => target.FocusControl();
            SemanticProperties.SetDescription(row, $"{label.Text}, {field.Error}");
            _rows.Add(row);
        }
        foreach (var message in form.FormErrors)
            _rows.Add(new TextBlock(Tokens.Text.Body, Tokens.Key.StatusErrorText, message).Wrapping());

        IsVisible = invalid.Count > 0 || form.FormErrors.Count > 0;
        _count.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, CountFormat, invalid.Count);
        _count.IsVisible = invalid.Count > 0;
        _spoken = string.Join(", ", new[] { invalid.Count > 0 ? _count.Text : null }.Concat(form.FormErrors).Where(s => s is not null));
        SemanticProperties.SetDescription(this, _spoken);
    }

    /// <summary>Takes keyboard focus and announces the count, after a refused submit.</summary>
    internal void FocusAndAnnounce()
    {
        KeyInput.Focus(this);
        if (_rows.Count > 0 && _rows[0] is View first) first.SetSemanticFocus();
        SemanticScreenReader.Default.Announce(_spoken);
    }

    protected override void Restyle()
    {
        _count.Type = Palette.IsExtremo ? Tokens.Text.ExLabel : Tokens.Text.Section;
        _frame.FillInk = Tokens.Key.Bg;
    }
}
