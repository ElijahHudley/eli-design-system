// Depends on: Controls/Inputs/Stepper.cs, Controls/Forms/Form.cs, Controls/Forms/FormField.cs, Controls/Actions.cs (Button)
using System.Collections.ObjectModel;

namespace StudioEli;

/// <summary>
/// FormSteps splits a form into steps (shared/07): a Stepper on top, one page per step, Back and Next below.
/// Next validates only the current page's fields; values stay across steps because every page stays loaded.
/// The last step submits the enclosing Form. Put it inside a Form.
/// </summary>
public class FormSteps : ThemedView
{
    public static readonly BindableProperty StepsProperty = Prop<FormSteps, IList<string>?>(nameof(Steps), null,
        changed: (s, _, n) => s._stepper.Steps = n);
    public static readonly BindableProperty CurrentProperty = Prop<FormSteps, int>(nameof(Current), 0, BindingMode.TwoWay,
        changed: (s, _, n) => s._stepper.Current = n);
    public static readonly BindableProperty NextTextProperty = Prop<FormSteps, string>(nameof(NextText), "Next");
    public static readonly BindableProperty BackTextProperty = Prop<FormSteps, string>(nameof(BackText), "Back");
    public static readonly BindableProperty SubmitTextProperty = Prop<FormSteps, string>(nameof(SubmitText), "Submit");

    /// <summary>The step names shown in the Stepper.</summary>
    public IList<string>? Steps { get => (IList<string>?)GetValue(StepsProperty); set => SetValue(StepsProperty, value); }
    public int Current { get => (int)GetValue(CurrentProperty); set => SetValue(CurrentProperty, value); }
    public string NextText { get => (string)GetValue(NextTextProperty); set => SetValue(NextTextProperty, value); }
    public string BackText { get => (string)GetValue(BackTextProperty); set => SetValue(BackTextProperty, value); }
    public string SubmitText { get => (string)GetValue(SubmitTextProperty); set => SetValue(SubmitTextProperty, value); }

    /// <summary>One view per step, in order.</summary>
    public ObservableCollection<View> Pages { get; } = [];

    readonly Stepper _stepper = new() { AllowsBack = true };
    readonly Grid _pages = new();
    readonly Button _back = new() { Variant = ButtonVariant.Secondary };
    readonly Button _next = new() { Variant = ButtonVariant.Primary, TrailingArrow = true };
    CancellationTokenSource? _lifetime;
    bool _moving;

    public FormSteps()
    {
        _stepper.CurrentChanged += (_, i) => Current = i;
        Pages.CollectionChanged += (_, _) =>
        {
            _pages.Clear();
            foreach (var page in Pages) _pages.Add(page);
            Refresh();
        };
        _back.Clicked += (_, _) =>
        {
            if (Current > 0) Current--;
        };
        _next.Clicked += OnNext;
        var actions = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)] };
        actions.Add(_back, 0);
        actions.Add(_next, 2);
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S24, Children = { _stepper, _pages, actions } };
        Loaded += (_, _) => _lifetime = new CancellationTokenSource();
        Unloaded += (_, _) =>
        {
            _lifetime?.Cancel();
            _lifetime?.Dispose();
            _lifetime = null;
        };
        Ready();
    }

    bool IsLast => Current >= Pages.Count - 1;

    static bool Inside(Element element, Element ancestor)
    {
        for (var e = element.Parent; e is not null; e = e.Parent)
            if (e == ancestor) return true;
        return false;
    }

    /// <summary>Validates the current page and moves on, or submits the form from the last page.</summary>
    public async Task<bool> NextAsync(CancellationToken cancellationToken)
    {
        if (_moving || Pages.Count == 0) return false;
        _moving = true;
        try
        {
            var form = Form.Of(this);
            if (IsLast)
            {
                if (form is null) return false;
                bool ok;
                _next.IsBusy = true;
                try
                {
                    ok = await form.SubmitAsync(cancellationToken);
                }
                finally
                {
                    _next.IsBusy = false;
                }
                // A field on an earlier page can still be invalid: show that page.
                if (!ok && form.Ordered().Find(f => f.Error is not null) is { } first)
                {
                    var page = Pages.ToList().FindIndex(p => Inside(first, p));
                    if (page >= 0 && page != Current)
                    {
                        Current = page;
                        first.FocusControl();
                    }
                }
                return ok;
            }

            if (form is not null)
            {
                var fields = form.Fields.Where(f => Inside(f, Pages[Current])).ToList();
                if (!await form.ValidateAsync(fields, cancellationToken))
                {
                    form.Ordered().Find(f => fields.Contains(f) && f.Error is not null)?.FocusControl();
                    return false;
                }
            }
            Current++;
            return true;
        }
        finally
        {
            _moving = false;
        }
    }

    async void OnNext(object? sender, EventArgs e)
    {
        try
        {
            await NextAsync(_lifetime?.Token ?? CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            // The page went away.
        }
    }

    protected override void Restyle()
    {
        if (Current >= Pages.Count && Pages.Count > 0) Current = Pages.Count - 1;
        for (var i = 0; i < Pages.Count; i++) Pages[i].IsVisible = i == Current;
        _back.Text = BackText;
        _back.IsVisible = Current > 0;
        _next.Text = IsLast ? SubmitText : NextText;
        _next.TrailingArrow = !IsLast;
    }
}
