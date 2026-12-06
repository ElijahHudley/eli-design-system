// Depends on: Controls/Forms/FormField.cs, Controls/Forms/FieldValidators.cs, Controls/Forms/IFormValueControl.cs, Controls/Forms/FormSummary.cs, Controls/Actions.cs (Button busy)
using System.Collections;
using System.ComponentModel;
using System.Windows.Input;

namespace StudioEli;

/// <summary>When field errors appear (shared/07, Validation model). A field is never invalid before it is touched or the form submitted.</summary>
public enum FormValidationMode
{
    /// <summary>Errors appear after the first submit, then update on every change.</summary>
    OnSubmit,
    /// <summary>A field is checked when focus leaves it, then on every change.</summary>
    OnBlur,
    /// <summary>A field is checked on every change.</summary>
    OnChange,
}

/// <summary>A cross-field rule: reads every value and returns an error for <see cref="Field"/>, or null.</summary>
public sealed record FormRule(string Field, Func<IReadOnlyDictionary<string, object?>, string?> Check);

/// <summary>
/// Form owns submission: validation timing, server errors, busy state, focus on the first invalid field and reset
/// (shared/07, maui/11). Put the fields anywhere inside its Content; each FormField registers itself when loaded.
/// </summary>
public class Form : ContentView
{
    public static readonly BindableProperty ValidationModeProperty = BindableProperty.Create(
        nameof(ValidationMode), typeof(FormValidationMode), typeof(Form), FormValidationMode.OnSubmit);
    public static readonly BindableProperty IsBusyProperty = BindableProperty.Create(
        nameof(IsBusy), typeof(bool), typeof(Form), false, BindingMode.TwoWay, propertyChanged: (b, _, n) => ((Form)b).OnBusy((bool)n));
    public static readonly BindableProperty ModelProperty = BindableProperty.Create(
        nameof(Model), typeof(object), typeof(Form), null, propertyChanged: (b, o, n) => ((Form)b).OnModel(o, n));
    public static readonly BindableProperty ServerErrorsProperty = BindableProperty.Create(
        nameof(ServerErrors), typeof(IDictionary<string, IReadOnlyList<string>>), typeof(Form), null,
        propertyChanged: (b, _, n) => ((Form)b).ApplyServerErrors((IDictionary<string, IReadOnlyList<string>>?)n));
    public static readonly BindableProperty SubmitCommandProperty = BindableProperty.Create(nameof(SubmitCommand), typeof(ICommand), typeof(Form));
    public static readonly BindableProperty InvalidCommandProperty = BindableProperty.Create(nameof(InvalidCommand), typeof(ICommand), typeof(Form));
    public static readonly BindableProperty SubmitButtonProperty = BindableProperty.Create(
        nameof(SubmitButton), typeof(Button), typeof(Form), null, propertyChanged: (b, o, n) => ((Form)b).OnSubmitButton((Button?)o, (Button?)n));

    public FormValidationMode ValidationMode { get => (FormValidationMode)GetValue(ValidationModeProperty); set => SetValue(ValidationModeProperty, value); }
    /// <summary>True while a submit runs. Submit is blocked meanwhile and the SubmitButton shows its busy bar.</summary>
    public bool IsBusy { get => (bool)GetValue(IsBusyProperty); set => SetValue(IsBusyProperty, value); }
    /// <summary>
    /// The view model. When it implements INotifyDataErrorInfo its errors show on the field with the same Name,
    /// next to the field's own rules.
    /// </summary>
    public object? Model { get => GetValue(ModelProperty); set => SetValue(ModelProperty, value); }
    /// <summary>Field name → messages from the server. Each clears when its field is edited; unknown names go to the summary.</summary>
    public IDictionary<string, IReadOnlyList<string>>? ServerErrors
    {
        get => (IDictionary<string, IReadOnlyList<string>>?)GetValue(ServerErrorsProperty);
        set => SetValue(ServerErrorsProperty, value);
    }
    /// <summary>Executed with the values (IReadOnlyDictionary&lt;string, object?&gt;) when the form is valid.</summary>
    public ICommand? SubmitCommand { get => (ICommand?)GetValue(SubmitCommandProperty); set => SetValue(SubmitCommandProperty, value); }
    /// <summary>Executed with the error map when a submit is refused.</summary>
    public ICommand? InvalidCommand { get => (ICommand?)GetValue(InvalidCommandProperty); set => SetValue(InvalidCommandProperty, value); }
    /// <summary>The primary button. Pressing it submits; it shows Busy while the submit runs.</summary>
    public Button? SubmitButton { get => (Button?)GetValue(SubmitButtonProperty); set => SetValue(SubmitButtonProperty, value); }

    /// <summary>The async submit. Awaited inside SubmitAsync; IsBusy stays on until it finishes.</summary>
    public Func<IReadOnlyDictionary<string, object?>, CancellationToken, Task>? SubmitHandler { get; set; }

    /// <summary>Rules that compare fields, such as two passwords that must match. Run after each field's own rules.</summary>
    public IList<FormRule> Rules { get; } = new List<FormRule>();

    /// <summary>Resets every field to the value it had when it registered and clears all errors.</summary>
    public ICommand ResetCommand { get; }

    /// <summary>True once a submit was attempted, until Reset.</summary>
    public bool IsSubmitted { get; private set; }

    /// <summary>True when any field differs from its default.</summary>
    public bool IsDirty => _fields.Exists(f => f.IsDirty);

    /// <summary>Server errors that belong to no field. Shown by FormSummary.</summary>
    public IReadOnlyList<string> FormErrors => _formErrors;

    public IReadOnlyList<FormField> Fields => _fields;

    public event EventHandler? DirtyChanged;
    /// <summary>Raised when any field's shown error changes.</summary>
    public event EventHandler? ErrorsChanged;

    readonly List<FormField> _fields = [];
    readonly List<string> _formErrors = [];
    CancellationTokenSource? _lifetime;
    bool _submitting, _dirty;

    internal FormSummary? Summary { get; set; }

    public Form()
    {
        ResetCommand = new Command(Reset);
        Loaded += (_, _) => _lifetime = new CancellationTokenSource();
        Unloaded += (_, _) =>
        {
            _lifetime?.Cancel();
            _lifetime?.Dispose();
            _lifetime = null;
        };
    }

    /// <summary>The nearest Form above <paramref name="element"/>.</summary>
    public static Form? Of(Element? element)
    {
        for (var e = element?.Parent; e is not null; e = e.Parent)
            if (e is Form form) return form;
        return null;
    }

    internal void Register(FormField field)
    {
        if (_fields.Contains(field)) return;
        _fields.Add(field);
        if (Model is INotifyDataErrorInfo model) field.SetModelError(FirstError(model, field.FullName));
        if (ServerErrors is { } server && server.TryGetValue(field.FullName, out var messages) && messages.Count > 0)
            field.SetServerError(messages[0]);
    }

    internal void Unregister(FormField field) => _fields.Remove(field);

    /// <summary>Called by a field after its value or error changed.</summary>
    internal void FieldChanged()
    {
        var dirty = IsDirty;
        if (dirty != _dirty)
        {
            _dirty = dirty;
            DirtyChanged?.Invoke(this, EventArgs.Empty);
        }
        ErrorsChanged?.Invoke(this, EventArgs.Empty);
        if (!IsSubmitted || Summary is null) return;
        // The summary walks the tree for visual order, so only when the set of invalid fields or messages changes.
        var key = string.Join("\n", _fields.Where(f => f.Error is not null).Select(f => $"{f.FullName}\t{f.Error}").Concat(_formErrors));
        if (key == _summaryKey) return;
        _summaryKey = key;
        Summary.Update(this);
    }

    string? _summaryKey;

    /// <summary>Every enabled field's value by its full name. Disabled fields are not submitted; read-only ones are.</summary>
    public IReadOnlyDictionary<string, object?> Values()
    {
        var values = new Dictionary<string, object?>();
        foreach (var field in Ordered())
            if (field.IsSubmittable && !string.IsNullOrEmpty(field.Name)) values[field.FullName] = field.Value;
        return values;
    }

    /// <summary>The fields in visual order: a tree walk, done only on submit and summary updates.</summary>
    internal List<FormField> Ordered()
    {
        var ordered = new List<FormField>();
        void Walk(Element e)
        {
            if (e is FormField f && _fields.Contains(f)) ordered.Add(f);
            foreach (var child in ((IVisualTreeElement)e).GetVisualChildren())
                if (child is Element ce) Walk(ce);
        }
        Walk(this);
        foreach (var f in _fields)
            if (!ordered.Contains(f)) ordered.Add(f);
        return ordered;
    }

    /// <summary>Runs every rule on <paramref name="fields"/> (all fields when null), cross-field rules included. Shows the errors.</summary>
    public async Task<bool> ValidateAsync(IEnumerable<FormField>? fields, CancellationToken cancellationToken)
    {
        var targets = (fields ?? Ordered()).ToList();
        foreach (var f in targets) f.Touch();
        var results = await Task.WhenAll(targets.Select(f => f.ValidateAsync(debounce: false, cancellationToken)));
        var valid = results.All(r => r);
        var values = Values();
        foreach (var f in targets) f.SetCrossError(null);
        foreach (var rule in Rules)
        {
            if (targets.Find(f => f.FullName == rule.Field) is not { } field || field.HasRuleError) continue;
            if (rule.Check(values) is { } message)
            {
                field.SetCrossError(message);
                valid = false;
            }
        }
        return valid && targets.TrueForAll(f => f.Error is null);
    }

    /// <summary>
    /// Touches every field, runs all rules (awaiting async ones), and then either moves focus to the summary or the
    /// first invalid field, or runs SubmitHandler and SubmitCommand. Returns true when the submit went through.
    /// A second call while one runs returns false at once.
    /// </summary>
    public async Task<bool> SubmitAsync(CancellationToken cancellationToken = default)
    {
        if (_submitting || IsBusy) return false;
        _submitting = true;
        try
        {
            IsSubmitted = true;
            _formErrors.Clear();
            foreach (var f in _fields) f.SetServerError(null);

            if (!await ValidateAsync(null, cancellationToken))
            {
                Refused();
                return false;
            }

            IsBusy = true;
            var values = Values();
            if (SubmitHandler is { } handler) await handler(values, cancellationToken);
            if (SubmitCommand?.CanExecute(values) == true) SubmitCommand.Execute(values);

            // A server answer set during the handler can still refuse the submit.
            if (_fields.Exists(f => f.Error is not null) || _formErrors.Count > 0)
            {
                Refused();
                return false;
            }
            Summary?.Update(this);
            return true;
        }
        finally
        {
            IsBusy = false;
            _submitting = false;
        }
    }

    void Refused()
    {
        var errors = Errors();
        _summaryKey = null;
        Summary?.Update(this);
        if (Summary is { IsVisible: true } summary) summary.FocusAndAnnounce();
        else if (Ordered().Find(f => f.Error is not null) is { } first)
        {
            first.FocusControl();
            SemanticScreenReader.Default.Announce($"{first.Label}, {first.Error}");
        }
        if (InvalidCommand?.CanExecute(errors) == true) InvalidCommand.Execute(errors);
    }

    /// <summary>The shown errors by field name.</summary>
    public IReadOnlyDictionary<string, string> Errors()
    {
        var map = new Dictionary<string, string>();
        foreach (var f in Ordered())
            if (f.Error is { } e) map[f.FullName] = e;
        return map;
    }

    /// <summary>Restores every field's default, clears errors and the submitted state.</summary>
    public void Reset()
    {
        IsSubmitted = false;
        _formErrors.Clear();
        foreach (var f in _fields.ToArray()) f.Reset();
        _summaryKey = null;
        Summary?.Update(this);
        FieldChanged();
    }

    void ApplyServerErrors(IDictionary<string, IReadOnlyList<string>>? errors)
    {
        _formErrors.Clear();
        foreach (var f in _fields) f.SetServerError(null);
        if (errors is null) return;
        foreach (var (name, messages) in errors)
        {
            if (messages.Count == 0) continue;
            if (_fields.Find(f => f.FullName == name) is { } field) field.SetServerError(messages[0]);
            else _formErrors.AddRange(messages);
        }
        IsSubmitted = true;
        FieldChanged();
    }

    void OnModel(object? oldModel, object? newModel)
    {
        if (oldModel is INotifyDataErrorInfo o) o.ErrorsChanged -= OnModelErrors;
        if (newModel is INotifyDataErrorInfo n)
        {
            n.ErrorsChanged += OnModelErrors;
            foreach (var f in _fields) f.SetModelError(FirstError(n, f.FullName));
        }
        else
        {
            foreach (var f in _fields) f.SetModelError(null);
        }
    }

    void OnModelErrors(object? sender, DataErrorsChangedEventArgs e)
    {
        if (sender is not INotifyDataErrorInfo model) return;
        foreach (var f in _fields)
            if (string.IsNullOrEmpty(e.PropertyName) || f.FullName == e.PropertyName) f.SetModelError(FirstError(model, f.FullName));
    }

    static string? FirstError(INotifyDataErrorInfo model, string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        IEnumerable errors = model.GetErrors(name);
        foreach (var e in errors)
            if (e?.ToString() is { Length: > 0 } text) return text;
        return null;
    }

    void OnBusy(bool busy)
    {
        if (SubmitButton is { } button) button.IsBusy = busy;
    }

    void OnSubmitButton(Button? oldButton, Button? newButton)
    {
        if (oldButton is not null) oldButton.Clicked -= OnSubmitClicked;
        if (newButton is not null) newButton.Clicked += OnSubmitClicked;
    }

    async void OnSubmitClicked(object? sender, EventArgs e)
    {
        try
        {
            await SubmitAsync(_lifetime?.Token ?? CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            // The page went away mid-submit.
        }
    }
}
