// Depends on: Controls/Forms/IFormValueControl.cs, Controls/Forms/FieldValidators.cs, Controls/Forms/Form.cs
using System.Collections;

namespace StudioEli;

/// <summary>A container that prefixes the names of the fields inside it, such as one FieldArray row ("Items[0].").</summary>
interface IFieldScope
{
    string Prefix { get; }
}

/// <summary>
/// FormField wraps any input that implements IFormValueControl (shared/07): label, required mark, the control,
/// the error line and an optional count line. It runs the field's rules and reports to the enclosing Form.
/// </summary>
[ContentProperty(nameof(Child))]
public class FormField : ThemedView
{
    public static readonly BindableProperty NameProperty = Prop<FormField, string>(nameof(Name), "");
    public static readonly BindableProperty LabelProperty = Prop<FormField, string>(nameof(Label), "");
    public static readonly BindableProperty IsRequiredProperty = Prop<FormField, bool>(nameof(IsRequired), false);
    public static readonly BindableProperty ChildProperty = Prop<FormField, View?>(nameof(Child), null,
        changed: (f, o, n) => f.Attach(o, n));
    public static readonly BindableProperty ErrorMessageProperty = Prop<FormField, string?>(nameof(ErrorMessage), null,
        changed: (f, _, _) => f.Changed());
    public static readonly BindableProperty CountLimitProperty = Prop<FormField, int>(nameof(CountLimit), 0);

    /// <summary>Key in the submitted values and in the error maps.</summary>
    public string Name { get => (string)GetValue(NameProperty); set => SetValue(NameProperty, value); }
    /// <summary>Shown above the control in the label style. Required: a field never relies on its placeholder.</summary>
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>Adds the required rule and the * mark, announced as "required".</summary>
    public bool IsRequired { get => (bool)GetValue(IsRequiredProperty); set => SetValue(IsRequiredProperty, value); }
    /// <summary>The input. Any IFormValueControl takes part in validation; other views are only laid out.</summary>
    public View? Child { get => (View?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }
    /// <summary>An error set from outside. It wins over every rule until cleared.</summary>
    public string? ErrorMessage { get => (string?)GetValue(ErrorMessageProperty); set => SetValue(ErrorMessageProperty, value); }
    /// <summary>When above 0, shows the "12 / 80" count line under the control. The count gives way to an error.</summary>
    public int CountLimit { get => (int)GetValue(CountLimitProperty); set => SetValue(CountLimitProperty, value); }

    /// <summary>Synchronous rules, run in order after Required.</summary>
    public IList<IFieldValidator> Validators { get; } = new List<IFieldValidator>();
    /// <summary>Asynchronous rules, run after the synchronous ones pass.</summary>
    public IList<IAsyncFieldValidator> AsyncValidators { get; } = new List<IAsyncFieldValidator>();

    /// <summary>The error on show, or null.</summary>
    public string? Error { get; private set; }
    public bool IsTouched { get; private set; }
    public bool IsDirty { get; private set; }
    /// <summary>True while an async rule is running.</summary>
    public bool IsValidating { get; private set; }

    /// <summary>The name including any FieldArray prefix, such as Items[0].Title.</summary>
    public string FullName
    {
        get
        {
            var name = Name;
            for (var e = Parent; e is not null && e is not Form; e = e.Parent)
                if (e is IFieldScope scope) name = scope.Prefix + name;
            return name;
        }
    }

    public object? Value => _control?.FormValue;

    static readonly TextStyle MessageType = Tokens.Text.Label.Tracked(.14);

    readonly TextBlock _label = new(Tokens.Text.Label, Tokens.Key.InkMuted);
    readonly TextBlock _required = new(Tokens.Text.Label, Tokens.Key.AccentText, "*") { IsVisible = false };
    readonly HorizontalStackLayout _labelRow;
    readonly ContentView _slot = new();
    readonly Box _busy = new(Tokens.Key.AccentText) { HeightRequest = Tokens.Stroke.Indicator, HorizontalOptions = LayoutOptions.Start, IsVisible = false };
    readonly TextBlock _message = new(MessageType, Tokens.Key.StatusErrorText);
    readonly TextBlock _count = new(Tokens.Text.Meta, Tokens.Key.InkMuted) { HorizontalOptions = LayoutOptions.End };
    readonly Grid _messageRow = new() { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = Tokens.Space.S12 };
    IFormValueControl? _control;
    Form? _form;
    object? _default;
    string? _ruleError, _crossError, _serverError, _modelError;
    CancellationTokenSource? _validation;
    bool _hasDefault;

    public FormField()
    {
        _labelRow = new HorizontalStackLayout { Spacing = Tokens.Space.S4, Children = { _label, _required } };
        _messageRow.Add(_message, 0);
        _messageRow.Add(_count, 1);
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { _labelRow, _slot, _busy, _messageRow } };
        Loaded += (_, _) =>
        {
            _form = Form.Of(this);
            _form?.Register(this);
        };
        Unloaded += (_, _) =>
        {
            _validation?.Cancel();
            this.AbortAnimation("se-validating");
            _form?.Unregister(this);
            _form = null;
        };
        Ready();
    }

    internal bool IsSubmittable => Child is { IsEnabled: true };
    internal bool HasRuleError => _ruleError is not null;

    FormValidationMode Mode => _form?.ValidationMode ?? FormValidationMode.OnBlur;
    bool Submitted => _form?.IsSubmitted == true;
    bool Shows => IsTouched || Submitted;

    public bool FocusControl() => _control?.FocusControl() ?? false;

    void Attach(View? oldChild, View? newChild)
    {
        if (oldChild is IFormValueControl old)
        {
            old.FormValueChanged -= OnValueChanged;
            old.FormBlurred -= OnBlurred;
        }
        _slot.Content = newChild;
        _control = newChild as IFormValueControl;
        if (_control is not null)
        {
            _control.FormValueChanged += OnValueChanged;
            _control.FormBlurred += OnBlurred;
            _default = Snapshot(_control.FormValue);
            _hasDefault = true;
        }
    }

    /// <summary>Copies collection values so a later edit in place does not move the default.</summary>
    static object? Snapshot(object? value) => value is IEnumerable e and not string ? e.Cast<object?>().ToList() : value;

    static bool Same(object? a, object? b)
    {
        if (a is IEnumerable ea and not string && b is IEnumerable eb and not string) return ea.Cast<object?>().SequenceEqual(eb.Cast<object?>());
        return Equals(a, b);
    }

    async void OnValueChanged(object? sender, EventArgs e)
    {
        IsDirty = _hasDefault && !Same(_default, Value);
        _serverError = null;
        if (Mode == FormValidationMode.OnChange) IsTouched = true;
        var live = Submitted || Mode == FormValidationMode.OnChange || (Mode == FormValidationMode.OnBlur && IsTouched);
        if (!live)
        {
            Changed();
            return;
        }
        try
        {
            await ValidateAsync(debounce: true, CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer value.
        }
    }

    async void OnBlurred(object? sender, EventArgs e)
    {
        IsTouched = true;
        if (Mode == FormValidationMode.OnSubmit && !Submitted)
        {
            Changed();
            return;
        }
        try
        {
            await ValidateAsync(debounce: false, CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer value.
        }
    }

    internal void Touch() => IsTouched = true;

    string? RunRules(object? value)
    {
        if (IsRequired && FieldValue.IsEmpty(value)) return "Required";
        foreach (var rule in Validators)
            if (rule.Validate(value) is { } message) return message;
        return null;
    }

    /// <summary>
    /// Runs the rules on the current value. Async rules are debounced while typing, cancelled by a newer value, and a
    /// stale result never lands. Returns true when the field has no rule error.
    /// </summary>
    public async Task<bool> ValidateAsync(bool debounce, CancellationToken cancellationToken)
    {
        _validation?.Cancel();
        var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _validation = cts;
        var value = Value;
        _crossError = null;
        _ruleError = RunRules(value);

        if (_ruleError is null && AsyncValidators.Count > 0)
        {
            SetValidating(true);
            try
            {
                foreach (var rule in AsyncValidators)
                {
                    if (debounce) await Task.Delay(rule.Debounce, cts.Token);
                    var message = await rule.ValidateAsync(value, cts.Token);
                    cts.Token.ThrowIfCancellationRequested();
                    if (message is null) continue;
                    _ruleError = message;
                    break;
                }
            }
            catch (OperationCanceledException) when (_validation != cts)
            {
                // A newer run owns the field now.
                return _ruleError is null;
            }
            finally
            {
                if (_validation == cts) SetValidating(false);
            }
        }

        if (_validation == cts) Changed();
        return _ruleError is null;
    }

    internal void SetCrossError(string? message)
    {
        _crossError = message;
        Changed();
    }

    internal void SetServerError(string? message)
    {
        _serverError = message;
        Changed();
    }

    internal void SetModelError(string? message)
    {
        _modelError = message;
        Changed();
    }

    /// <summary>Back to the registered default, untouched, with no errors.</summary>
    public void Reset()
    {
        if (_control is not null && _hasDefault) _control.FormValue = Snapshot(_default);
        // After the value: the change above may have started a run, and it must not land.
        _validation?.Cancel();
        SetValidating(false);
        IsTouched = IsDirty = false;
        _ruleError = _crossError = _serverError = null;
        Changed();
    }

    void SetValidating(bool on)
    {
        IsValidating = on;
        _busy.IsVisible = on;
        if (!on || Handler is null)
        {
            this.AbortAnimation("se-validating");
            return;
        }
        // The indeterminate band: functional progress, kept under reduced motion.
        new Animation(v =>
        {
            var w = _slot.Width;
            _busy.WidthRequest = w * .34;
            _busy.TranslationX = v * w * .66;
        }, 0, 1, Easing.Linear).Commit(this, "se-validating", 16, 1200, repeat: () => IsValidating);
    }

    void Changed()
    {
        var shown = ErrorMessage
            ?? _serverError
            ?? (Shows ? _ruleError ?? _crossError ?? _modelError : null);
        var appeared = shown is not null && shown != Error;
        Error = shown;
        if (_control is not null) _control.IsInvalid = shown is not null;
        Refresh();
        if (appeared && !Submitted) SemanticScreenReader.Default.Announce($"{Label}, {shown}");
        _form?.FieldChanged();
    }

    protected override void Restyle()
    {
        var p = Palette;
        _label.Text = Label;
        _label.Type = _required.Type = Tokens.Trait.FieldLabel(p);
        _label.Ink = Tokens.Trait.FieldLabelInk(p);
        _labelRow.IsVisible = !string.IsNullOrEmpty(Label);
        _required.IsVisible = IsRequired;
        AutomationProperties.SetIsInAccessibleTree(_required, false);
        ((VerticalStackLayout)Content).Spacing = p.IsExtremo ? Tokens.Space.S8 : Tokens.Space.S6;

        _message.Text = Error is null ? "" : $"! {Error}";
        _message.Type = p.IsExtremo ? Tokens.Text.ExMeta.Tracked(.12) : MessageType;
        var length = FieldValue.Text(Value).Length;
        _count.IsVisible = CountLimit > 0 && Error is null;
        _count.Text = $"{length} / {CountLimit}";
        _count.Ink = length > CountLimit ? Tokens.Key.StatusErrorText : Tokens.Key.InkMuted;
        _messageRow.IsVisible = Error is not null || _count.IsVisible;

        // The control keeps its own name; the field's label, required state and error go to the group.
        SemanticProperties.SetDescription(_labelRow, IsRequired ? $"{Label}, required" : Label);
        if (Child is not null) SemanticProperties.SetHint(Child, Error ?? "");
    }
}
