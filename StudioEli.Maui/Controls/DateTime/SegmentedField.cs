// Depends on: Controls/DateTime/CalendarEngine.cs, Controls/Inputs/KeyInput.cs, Controls/Forms/IFormValueControl.cs, Controls/Forms.cs (BareEntry)
using System.Globalization;

namespace StudioEli;

/// <summary>
/// The segmented entry shared by DateField and TimeField (prefab §2): a Field frame holding one cell per
/// segment. Arrows step a segment with wrap, typing replaces it, Left and Right move between segments.
/// The focused segment takes the selected-bg trait. On touch a hidden numeric entry receives the digits.
/// </summary>
public abstract class SegmentedField : ThemedView, IFormValueControl
{
    public static readonly BindableProperty LabelProperty = Prop<SegmentedField, string>(nameof(Label), "");
    public static readonly BindableProperty ErrorProperty = Prop<SegmentedField, string?>(nameof(Error), null);
    public static readonly BindableProperty IsRequiredProperty = Prop<SegmentedField, bool>(nameof(IsRequired), false);
    public static readonly BindableProperty IsInvalidProperty = Prop<SegmentedField, bool>(nameof(IsInvalid), false);
    public static readonly BindableProperty IsReadOnlyProperty = Prop<SegmentedField, bool>(nameof(IsReadOnly), false);
    public static readonly BindableProperty DensityProperty = Prop<SegmentedField, Density>(nameof(Density), Density.Comfortable);
    public static readonly BindableProperty CultureProperty = Prop<SegmentedField, CultureInfo?>(nameof(Culture), null, structure: true);

    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>The error message, or null. Shown under the field after "! ".</summary>
    public string? Error { get => (string?)GetValue(ErrorProperty); set => SetValue(ErrorProperty, value); }
    public bool IsRequired { get => (bool)GetValue(IsRequiredProperty); set => SetValue(IsRequiredProperty, value); }
    /// <summary>Invalid border without a message. Set by a FormField, or by the field itself for an impossible value.</summary>
    public bool IsInvalid { get => (bool)GetValue(IsInvalidProperty); set => SetValue(IsInvalidProperty, value); }
    public bool IsReadOnly { get => (bool)GetValue(IsReadOnlyProperty); set => SetValue(IsReadOnlyProperty, value); }
    public Density Density { get => (Density)GetValue(DensityProperty); set => SetValue(DensityProperty, value); }
    /// <summary>Culture of segment order, separators and AM / PM, or null for the current culture.</summary>
    public CultureInfo? Culture { get => (CultureInfo?)GetValue(CultureProperty); set => SetValue(CultureProperty, value); }

    public event EventHandler? FormValueChanged;
    public event EventHandler? FormBlurred;

    static readonly TextStyle MessageType = Tokens.Text.Label.Tracked(.14);

    readonly TextBlock _label = new(Tokens.Text.Label, Tokens.Key.InkMuted);
    readonly TextBlock _required = new(Tokens.Text.Label, Tokens.Key.AccentText, "*") { IsVisible = false };
    readonly HorizontalStackLayout _labelRow = new() { Spacing = Tokens.Space.S4 };
    readonly Panel _frame = new();
    readonly HorizontalStackLayout _segmentRow = new() { VerticalOptions = LayoutOptions.Center };
    readonly ContentView _trailing = new();
    readonly TextBlock _message = new(MessageType, Tokens.Key.StatusErrorText) { IsVisible = false };
    readonly List<(SegmentKind Kind, Cell Cell, Box Fill, TextBlock Text)> _cells = [];
    readonly Dictionary<SegmentKind, int?> _values = [];
    readonly BareEntry? _entry;
    int _index;
    int? _typed;
    bool _syncing;

    protected SegmentedField()
    {
        var inner = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)] };
        inner.Add(_segmentRow, 0);
        inner.Add(_trailing, 1);
        if (Platform.IsTouch)
        {
            // The hidden entry: one point wide, holding a sentinel space so a backspace still reports a change.
            _entry = new BareEntry { Keyboard = Keyboard.Numeric, Text = " ", WidthRequest = 1, HeightRequest = 1, Opacity = .02, HorizontalOptions = LayoutOptions.Start };
            AutomationProperties.SetIsInAccessibleTree(_entry, false);
            _entry.TextChanged += OnEntryText;
            _entry.Focused += (_, _) => Refresh();
            _entry.Unfocused += (_, _) => Blurred();
            inner.Add(_entry, 0);
        }
        _frame.Content = inner;
        _labelRow.Add(_label);
        _labelRow.Add(_required);
        Content = new VerticalStackLayout
        {
            Spacing = Tokens.Space.S6,
            Children = { _labelRow, _frame, _message },
        };
        KeyInput.Attach(this, OnKey, focused =>
        {
            if (focused) _typed = null;
            if (!focused) Blurred();
            else Refresh();
        });
        KeyInput.AddPointerReset(this);
    }

    public abstract object? FormValue { get; set; }

    public bool FocusControl() => _entry?.Focus() ?? KeyInput.Focus(this);

    /// <summary>The segments in display order.</summary>
    protected abstract IReadOnlyList<SegmentKind> Order { get; }

    /// <summary>Text between two segments.</summary>
    protected abstract string Separator(SegmentKind before);

    /// <summary>Writes the segment values to the typed value, or reports an impossible combination.</summary>
    protected abstract void Commit();

    /// <summary>Reads the typed value into the segments.</summary>
    protected abstract void Load();

    /// <summary>The value an empty segment starts from when stepped.</summary>
    protected abstract int StartValue(SegmentKind kind);

    /// <summary>Limits of a segment given the others.</summary>
    protected abstract (int Min, int Max) LimitsOf(SegmentKind kind);

    /// <summary>Arrow step size of a segment.</summary>
    protected virtual int StepOf(SegmentKind kind) => 1;

    /// <summary>True when the segments name a value that cannot exist or is outside the limits.</summary>
    protected virtual bool IsImpossible => false;

    protected CultureInfo Cult => Culture ?? CultureInfo.CurrentCulture;

    /// <summary>A trailing cell inside the frame: the picker's calendar or clock button.</summary>
    internal View? Trailing
    {
        get => _trailing.Content;
        set => _trailing.Content = value;
    }

    /// <summary>The frame, for anchoring a picker's popover.</summary>
    internal View FieldFrame => _frame;

    protected int? this[SegmentKind kind]
    {
        get => _values.TryGetValue(kind, out var v) ? v : null;
        set => _values[kind] = value;
    }

    protected bool IsComplete => Order.All(k => this[k] is not null);
    protected bool IsEmpty => Order.All(k => this[k] is null);

    protected void RaiseValueChanged() => FormValueChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>Run Load without treating it as typing.</summary>
    protected void Reload()
    {
        if (_syncing) return;
        _syncing = true;
        Load();
        _syncing = false;
        Refresh();
    }

    void Blurred()
    {
        _typed = null;
        Refresh();
        FormBlurred?.Invoke(this, EventArgs.Empty);
    }

    protected override void Rebuild()
    {
        _segmentRow.Clear();
        _cells.Clear();
        var order = Order;
        for (var i = 0; i < order.Count; i++)
        {
            var index = i;
            var kind = order[i];
            var fill = new Box(Tokens.Key.Bg) { Opacity = 0 };
            var text = new TextBlock(Tokens.Text.Value) { HorizontalTextAlignment = TextAlignment.Center, Margin = new Thickness(2, 0) };
            var cell = new Cell(new Grid { Children = { fill, text } });
            cell.Clicked += (_, _) =>
            {
                if (!IsEnabled || IsReadOnly) return;
                _index = index;
                _typed = null;
                KeyInput.PointerUsed();
                if (_entry is not null) _entry.Focus();
                else KeyInput.Focus(this);
                if (kind == SegmentKind.DayPeriod && _entry is not null) Change(kind, this[kind] is 1 ? 0 : 1);
                Refresh();
            };
            _segmentRow.Add(cell);
            _cells.Add((kind, cell, fill, text));
            if (i < order.Count - 1)
            {
                var separator = new TextBlock(Tokens.Text.Value, Tokens.Key.InkFaint, Separator(kind));
                AutomationProperties.SetIsInAccessibleTree(separator, false);
                _segmentRow.Add(separator);
            }
        }
        _index = Math.Clamp(_index, 0, Math.Max(0, order.Count - 1));
        Reload();
    }

    bool OnKey(KeyPress k)
    {
        if (_cells.Count == 0 || IsReadOnly) return false;
        var kind = _cells[_index].Kind;
        switch (k.Key)
        {
            case KeyName.Left:
                Move(-1);
                return true;
            case KeyName.Right:
                Move(1);
                return true;
            case KeyName.Up or KeyName.Down:
                var (min, max) = LimitsOf(kind);
                var delta = (k.Key == KeyName.Up ? 1 : -1) * StepOf(kind);
                Change(kind, DateSegments.Step(this[kind], delta, min, max, kind, StartValue(kind)));
                _typed = null;
                return true;
            case KeyName.Backspace or KeyName.Delete:
                Clear();
                return true;
        }
        if (k.Char is { } ch) return TypeChar(ch);
        return false;
    }

    void Move(int direction)
    {
        _typed = null;
        _index = Math.Clamp(_index + direction, 0, _cells.Count - 1);
        Refresh();
    }

    void Clear()
    {
        if (_cells.Count == 0) return;
        var kind = _cells[_index].Kind;
        if (this[kind] is null && _index > 0) Move(-1);
        else Change(kind, null);
        _typed = null;
    }

    bool TypeChar(char ch)
    {
        var kind = _cells[_index].Kind;
        if (kind == SegmentKind.DayPeriod)
        {
            var c = char.ToLowerInvariant(ch);
            var am = Cult.DateTimeFormat.AMDesignator.ToLowerInvariant();
            var pm = Cult.DateTimeFormat.PMDesignator.ToLowerInvariant();
            if (c == 'a' || (am.Length > 0 && am[0] == c)) Change(kind, 0);
            else if (c == 'p' || (pm.Length > 0 && pm[0] == c)) Change(kind, 1);
            else return false;
            return true;
        }
        if (ch is < '0' or > '9') return false;
        var (_, max) = LimitsOf(kind);
        var value = DateSegments.Type(_typed, ch - '0', max, DateSegments.Digits(kind), out var advance);
        _typed = value;
        Change(kind, value);
        if (advance && _index < _cells.Count - 1)
        {
            _index++;
            _typed = null;
            Refresh();
        }
        return true;
    }

    void Change(SegmentKind kind, int? value)
    {
        this[kind] = value;
        if (!_syncing)
        {
            _syncing = true;
            Commit();
            _syncing = false;
        }
        Refresh();
    }

    void OnEntryText(object? sender, TextChangedEventArgs e)
    {
        if (_syncing || _entry is null) return;
        var text = e.NewTextValue ?? "";
        if (text.Length == 0) Clear();
        else foreach (var ch in text.Skip(1)) TypeChar(ch);
        _syncing = true;
        _entry.Text = " ";
        _syncing = false;
    }

    string Display(SegmentKind kind) => this[kind] is not { } v ? DateSegments.Placeholder(kind, Cult) : kind switch
    {
        SegmentKind.Year => v.ToString("0000", Cult),
        SegmentKind.DayPeriod => v == 0 ? Cult.DateTimeFormat.AMDesignator : Cult.DateTimeFormat.PMDesignator,
        _ => v.ToString("00", Cult),
    };

    protected override void Restyle()
    {
        var p = Palette;
        var focused = KeyInput.HasFocus(this) || _entry?.IsFocused == true;
        var hasError = !string.IsNullOrEmpty(Error);
        var invalid = hasError || IsInvalid || IsImpossible;

        _label.Text = Label;
        _label.Type = _required.Type = Tokens.Trait.FieldLabel(p);
        _label.Ink = Tokens.Trait.FieldLabelInk(p);
        _label.IsVisible = !string.IsNullOrEmpty(Label);
        _labelRow.IsVisible = _label.IsVisible;
        _required.IsVisible = IsRequired;

        var control = Density == Density.Compact ? Tokens.Dens.ControlCompact : p.IsExtremo ? Tokens.Sizes.Button : Tokens.Dens.ControlComfortable;
        var weight = focused && !IsReadOnly ? 2 : Tokens.Stroke.Hairline;
        _frame.HeightRequest = control;
        _frame.StrokeThickness = weight;
        _frame.Padding = new Thickness(Tokens.Space.S12 - 2 + (2 - weight), 0, 2 - weight, 0);
        _frame.FillInk = p.IsExtremo && IsEnabled ? Tokens.Key.Surface : null;
        _frame.StrokeInk = !IsEnabled ? Tokens.Key.Rule : invalid ? Tokens.Trait.ErrorBorder(p) : focused ? Tokens.Key.AccentText : Tokens.Key.Line;

        for (var i = 0; i < _cells.Count; i++)
        {
            var (kind, cell, fill, text) = _cells[i];
            var current = focused && i == _index && !IsReadOnly;
            text.Text = Display(kind);
            text.Type = p.IsExtremo ? Tokens.Text.ExBody.At(13) with { LineHeight = 1 } : Tokens.Text.Value with { LineHeight = 1 };
            fill.Ink = Tokens.Trait.SelectedBg(p);
            fill.Opacity = current ? 1 : 0;
            text.Ink = !IsEnabled ? Tokens.Key.InkFaint : current ? Tokens.Trait.SelectedFg(p) : this[kind] is null ? Tokens.Key.InkFaint : Tokens.Key.Ink;
            cell.InputTransparent = !IsEnabled || IsReadOnly;
            SemanticProperties.SetDescription(cell, $"{DateSegments.Name(kind)}, {(this[kind] is null ? "empty" : Display(kind))}");
        }
        foreach (var child in _segmentRow.Children)
            if (child is TextBlock separator) separator.Type = _cells.Count > 0 ? _cells[0].Text.Type : Tokens.Text.Value;

        _message.Text = hasError ? $"! {Error}" : "";
        _message.IsVisible = hasError;
        SemanticProperties.SetDescription(this, IsRequired ? $"{Label}, required" : Label);
        SemanticProperties.SetHint(this, hasError ? Error : "");
    }
}
