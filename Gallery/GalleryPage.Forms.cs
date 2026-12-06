using System.Collections.ObjectModel;
using StudioEli;
using Button = StudioEli.Button;

namespace design_system.Gallery;

public partial class GalleryPage
{
    /// <summary>One row of the FieldArray sample.</summary>
    sealed class ShotItem
    {
        public string Title { get; set; } = "";
        public string Lens { get; set; } = "";
    }

    static readonly string[] TakenEmails = ["studio@studioeli.com", "hello@studioeli.com"];

    IEnumerable<View> FormSections()
    {
        yield return Section("Form", BookingForm());
        yield return Section("Form steps", StepsForm());
        yield return Section("Checkbox group", Narrow(new CheckboxGroup
        {
            Label = "Deliverables",
            Items = ["Prints", "Album", "Digital files", "Film scans"],
            SelectedItems = ["Album"],
            SelectAllText = "All deliverables",
        }, 420));
        yield return Section("Fieldset and section", Narrow(new FormSection
        {
            Index = "02",
            Title = "Billing",
            Child = new Fieldset
            {
                Legend = "Address",
                IsEnabled = false,
                Child = new VerticalStackLayout
                {
                    Spacing = Tokens.Space.S16,
                    Children =
                    {
                        new FormField { Name = "Street", Label = "Street", Child = new Field { Text = "14 Harbour Row" } },
                        new FormField { Name = "City", Label = "City", Child = new Field { Text = "Lisbon" } },
                    },
                },
            },
        }, 560));
    }

    View BookingForm()
    {
        var form = new Form { ValidationMode = FormValidationMode.OnBlur };

        var name = new FormField { Name = "Name", Label = "Name", IsRequired = true, Child = new Field(), Validators = { new MinLengthRule(2) } };
        var email = new FormField
        {
            Name = "Email",
            Label = "Email",
            IsRequired = true,
            Child = new Field { Keyboard = Keyboard.Email },
            Validators = { new EmailRule() },
            AsyncValidators =
            {
                new AsyncCustomRule(async (value, ct) =>
                {
                    // Stands in for a server lookup.
                    await Task.Delay(700, ct);
                    return TakenEmails.Contains(FieldValue.Text(value).Trim(), StringComparer.OrdinalIgnoreCase) ? "Already registered" : null;
                }),
            },
        };
        var guests = new FormField
        {
            Name = "Guests",
            Label = "Guests",
            Child = new Field { Keyboard = Keyboard.Numeric, Text = "2" },
            Validators = { new RangeRule(1, 12) },
        };
        var password = new FormField
        {
            Name = "Password",
            Label = "Password",
            IsRequired = true,
            Child = new Field { IsPassword = true, CanReveal = true },
            Validators = { new MinLengthRule(8), new PatternRule(".*[0-9].*", "Needs a number") },
        };
        var confirm = new FormField { Name = "Confirm", Label = "Confirm password", IsRequired = true, Child = new Field { IsPassword = true } };
        var notes = new FormField
        {
            Name = "Notes",
            Label = "Notes",
            CountLimit = 200,
            Child = new Field { IsMultiline = true },
            Validators = { new MaxLengthRule(200) },
        };
        var date = new FormField
        {
            Name = "Code",
            Label = "Session code",
            Child = new Field { Placeholder = "S-000" },
            Validators = { new CustomRule(v => FieldValue.IsEmpty(v) || FieldValue.Text(v).StartsWith("S-", StringComparison.Ordinal) ? null : "Starts with S-") },
        };
        var deliverables = new FormField
        {
            Name = "Deliverables",
            Label = "Deliverables",
            IsRequired = true,
            Child = new CheckboxGroup { Items = ["Prints", "Album", "Digital files"], SelectAllText = "All" },
        };
        var print = new FormField { Name = "Print", Child = new Toggle { Label = "Rush printing" } };

        form.Rules.Add(new FormRule("Confirm", values =>
            Equals(values.GetValueOrDefault("Password"), values.GetValueOrDefault("Confirm")) ? null : "Passwords do not match"));

        var shots = new ObservableCollection<ShotItem> { new() { Title = "Portrait at window", Lens = "50mm" } };
        var shotList = new FieldArray
        {
            Name = "Shots",
            AddText = "Add shot",
            MaxItems = 5,
            ItemsSource = shots,
            ItemFactory = () => new ShotItem(),
            ItemTemplate = new DataTemplate(() =>
            {
                var title = new Field();
                title.SetBinding(Field.TextProperty, nameof(ShotItem.Title), BindingMode.TwoWay);
                var lens = new Field();
                lens.SetBinding(Field.TextProperty, nameof(ShotItem.Lens), BindingMode.TwoWay);
                return new VerticalStackLayout
                {
                    Spacing = Tokens.Space.S12,
                    Children =
                    {
                        new FormField { Name = "Title", Label = "Shot", IsRequired = true, Child = title },
                        new FormField { Name = "Lens", Label = "Lens", Child = lens },
                    },
                };
            }),
        };

        var submit = new Button { Text = "Book session", Variant = ButtonVariant.Primary };
        var reset = new Button { Text = "Reset", Variant = ButtonVariant.Secondary, Command = form.ResetCommand };
        var serverError = new Button { Text = "Server error", Variant = ButtonVariant.Ghost };
        serverError.Clicked += (_, _) => form.ServerErrors = new Dictionary<string, IReadOnlyList<string>>
        {
            ["Email"] = ["Domain blocked"],
            ["Booking"] = ["Studio closed that day"],
        };
        form.SubmitButton = submit;
        form.SubmitHandler = async (values, ct) =>
        {
            await Task.Delay(900, ct);
            if (FieldValue.Text(values.GetValueOrDefault("Name")).Equals("server", StringComparison.OrdinalIgnoreCase))
            {
                form.ServerErrors = new Dictionary<string, IReadOnlyList<string>> { ["Name"] = ["Name not accepted"] };
                return;
            }
            _toasts.Show($"Booked · {values.Count} values");
        };

        var actions = new FormActions();
        actions.Actions.Add(submit);
        actions.Actions.Add(reset);
        actions.Actions.Add(serverError);

        var fields = Tokens.Space.S16;
        form.Content = new VerticalStackLayout
        {
            Spacing = Tokens.Space.S32,
            Children =
            {
                new FormSummary(),
                new FormSection
                {
                    Index = "01",
                    Title = "Contact",
                    Child = new VerticalStackLayout { Spacing = fields, Children = { name, email, guests, password, confirm, date } },
                },
                new FormSection
                {
                    Index = "02",
                    Title = "Session",
                    Child = new VerticalStackLayout
                    {
                        Spacing = fields,
                        Children = { deliverables, print, notes, new Fieldset { Legend = "Shot list", Child = shotList } },
                    },
                },
                actions,
            },
        };
        return Narrow(form, 560);
    }

    View StepsForm()
    {
        var form = new Form();
        var steps = new FormSteps { Steps = ["Details", "Schedule", "Confirm"], SubmitText = "Book" };
        steps.Pages.Add(new VerticalStackLayout
        {
            Spacing = Tokens.Space.S16,
            Children =
            {
                new FormField { Name = "Client", Label = "Client", IsRequired = true, Child = new Field() },
                new FormField { Name = "Email", Label = "Email", IsRequired = true, Child = new Field { Keyboard = Keyboard.Email }, Validators = { new EmailRule() } },
            },
        });
        steps.Pages.Add(new VerticalStackLayout
        {
            Spacing = Tokens.Space.S16,
            Children =
            {
                new FormField { Name = "Date", Label = "Date", IsRequired = true, Child = new Field { Placeholder = "2026-12-14" }, Validators = { new PatternRule(@"\d{4}-\d{2}-\d{2}", "Use YYYY-MM-DD") } },
                new FormField { Name = "Hours", Label = "Hours", Child = new Field { Text = "2", Keyboard = Keyboard.Numeric }, Validators = { new RangeRule(1, 8) } },
            },
        });
        steps.Pages.Add(new VerticalStackLayout
        {
            Spacing = Tokens.Space.S16,
            Children =
            {
                new FormField { Name = "Terms", IsRequired = true, Child = new Checkbox { Label = "I accept the booking terms" } },
            },
        });
        form.SubmitHandler = async (values, ct) =>
        {
            await Task.Delay(600, ct);
            _toasts.Show($"Booked {values.GetValueOrDefault("Date")}");
        };
        form.Content = steps;
        return Narrow(form, 560);
    }
}
