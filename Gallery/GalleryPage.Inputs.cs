using StudioEli;
using Button = StudioEli.Button;
using Slider = StudioEli.Slider;
using Stepper = StudioEli.Stepper;

namespace design_system.Gallery;

public partial class GalleryPage
{
    /// <summary>The overlay layer popovers, menus and dialogs open in. Returned by InputOverlays.</summary>
    readonly OverlayHost _overlays = new();

    /// <summary>Gallery sections, one per control, built with Section(caption, views) and Row(views).</summary>
    IEnumerable<View> InputSections() =>
        LayoutSections()
            .Concat(ActionSections())
            .Concat(EntrySections())
            .Concat(OverlaySections())
            .Concat(DateTimeSections())
            .Concat(FormSections())
            .Concat(ConversationSections());

    /// <summary>Full-page overlay hosts these sections need; added last to the page's root grid.</summary>
    IEnumerable<View> InputOverlays()
    {
        yield return _overlays;
    }

    static View Swatch(string ink, double height = 48) => new Box(ink) { HeightRequest = height };

    static T Narrow<T>(T view, double width = 360) where T : View
    {
        view.MaximumWidthRequest = width;
        view.HorizontalOptions = LayoutOptions.Start;
        return view;
    }

    IEnumerable<View> LayoutSections()
    {
        yield return Section("Text",
            new Text(TextRole.Eyebrow, "Studio") { Index = "01", IsLive = true },
            new Text(TextRole.Display, "Library"),
            new Text(TextRole.Title, "Recent sittings"),
            new Text(TextRole.Label, "Exposure"),
            new Text(TextRole.Body, "Sittings are kept for ninety days after delivery, then archived to cold storage."),
            new Text(TextRole.Meta, "12 photos · 4 MB"),
            new Text(TextRole.Value, "1/250 · f2.8 · ISO 400"),
            new Text(TextRole.Code, "S-001"));

        yield return Section("Rule",
            new Rule(RuleTone.Line),
            new Rule(RuleTone.Rule) { Animate = true },
            new Rule(RuleTone.Faint),
            new Inline(Tokens.Space.S12, new Text(TextRole.Meta, "12 photos"), new Rule(RuleTone.Rule, vertical: true) { HeightRequest = 12 }, new Text(TextRole.Meta, "4 MB")));

        yield return Section("Stack and Inline",
            new Stack(Tokens.Space.S8, new Text(TextRole.Label, "Gap 8"), Swatch(Tokens.Key.Surface, 24), Swatch(Tokens.Key.Elevated, 24)),
            new Inline(Tokens.Space.S8, [.. new[] { "Weddings", "Portraits", "Film", "Editorial", "Events", "Commercial", "Archive", "Prints" }.Select(t => (View)new Chip { Text = t })]),
            new Inline(Tokens.Space.S12, new Text(TextRole.Label, "Before"), new Spacer(Tokens.Space.S40), new Text(TextRole.Label, "After a 40 spacer")));

        var page = new LayoutGrid();
        foreach (var (span, label) in new[] { (12, "12"), (8, "8"), (4, "4"), (4, "4"), (4, "4"), (4, "4"), (6, "6"), (6, "6") })
        {
            var cell = new Surface(Ground.Surface, new Text(TextRole.Meta, $"Span {label}") { Margin = new Thickness(Tokens.Space.S8) });
            LayoutGrid.SetSpan(cell, span);
            page.Add(cell);
        }
        yield return Section("Layout grid", page);

        var auto = new AutoGrid { MinItemWidth = 120, Gap = Tokens.Space.S8 };
        for (var i = 1; i <= 7; i++) auto.Add(new AspectRatio(1, new Surface(Ground.Elevated, new Text(TextRole.Code, $"C-0{i}") { Margin = new Thickness(Tokens.Space.S8) })));
        yield return Section("Auto grid and aspect ratio", auto,
            Narrow(new AspectRatio(16 / 9.0, new Box(Tokens.Key.Stage)), 320));

        yield return Section("Surface", Row(
            new Surface(Ground.Bg, new Text(TextRole.Label, "Bg") { Margin = new Thickness(Tokens.Space.S16) }),
            new Surface(Ground.Surface, new Text(TextRole.Label, "Surface") { Margin = new Thickness(Tokens.Space.S16) }),
            new Surface(Ground.Elevated, new Text(TextRole.Label, "Elevated") { Margin = new Thickness(Tokens.Space.S16) }),
            new Surface(Ground.Stage, new Text(TextRole.Label, "Stage") { Margin = new Thickness(Tokens.Space.S16) }),
            new Surface(Ground.Inverse, new Stack(Tokens.Space.S4, new Text(TextRole.Eyebrow, "Inverse") { Index = "02" }, new Text(TextRole.Body, "Join the list"), new Link("Sign in") { HasArrow = true })) { Padding = new Thickness(Tokens.Space.S16) }));

        yield return Section("Container", new Surface(Ground.Stage, new Container
        {
            MaxWidth = 480,
            Child = new Surface(Ground.Surface, new Text(TextRole.Body, "Content at a 480 cap, centred, with breakpoint gutters.") { Margin = new Thickness(Tokens.Space.S12) }),
        }));

        yield return Section("Split pane", new Panel
        {
            StrokeInk = Tokens.Key.Rule,
            HeightRequest = 180,
            Content = new SplitPane
            {
                Position = 200,
                Start = new Text(TextRole.Label, "Folders") { Margin = new Thickness(Tokens.Space.S12) },
                End = new SplitPane
                {
                    IsVertical = true,
                    Position = 90,
                    MinStart = 40,
                    MinEnd = 40,
                    Start = new Text(TextRole.Label, "Grid") { Margin = new Thickness(Tokens.Space.S12) },
                    End = new Text(TextRole.Label, "Filmstrip") { Margin = new Thickness(Tokens.Space.S12) },
                },
            },
        });
    }

    IEnumerable<View> ActionSections()
    {
        yield return Section("Button variants",
            Row(
                new Button { Text = "Book a sitting", Variant = ButtonVariant.Primary },
                new Button { Text = "Details", Variant = ButtonVariant.Secondary },
                new Button { Text = "Skip", Variant = ButtonVariant.Ghost }),
            Row(
                new Button { Text = "Join", Variant = ButtonVariant.Inverted },
                new Button { Text = "Delete", Variant = ButtonVariant.Danger },
                new Button { Text = "Sign in", Variant = ButtonVariant.Text, TrailingArrow = true }));

        var busy = new Button { Text = "Upload", Variant = ButtonVariant.Primary, Icon = IconKind.Download };
        busy.Clicked += async (_, _) =>
        {
            busy.IsBusy = true;
            await Task.Delay(2400);
            busy.IsBusy = false;
        };
        yield return Section("Button sizes and states",
            Row(
                new Button { Text = "Small", Size = ButtonSize.Sm },
                new Button { Text = "Medium", Size = ButtonSize.Md },
                new Button { Text = "Large", Size = ButtonSize.Lg },
                new Button { Text = "Continue", Size = ButtonSize.Xl, Variant = ButtonVariant.Primary, TrailingArrow = true }),
            Row(busy, new Button { Text = "Refresh", Icon = IconKind.Refresh }, new Button { Text = "Sold out", IsEnabled = false }));

        var shuffle = new IconButton(IconKind.Shuffle, "Shuffle") { TogglesOnClick = true, IsToggled = true };
        yield return Section("Icon button", Row(
            new IconButton(IconKind.Settings, "Settings"),
            shuffle,
            new IconButton(IconKind.Repeat, "Repeat") { TogglesOnClick = true, IsToggled = true, Badge = "1" },
            new IconButton(IconKind.Play, "Play") { IsFilled = true, Size = 48 },
            new IconButton(SymbolKind.Plus, "Add") { Size = 26 },
            new IconButton(IconKind.More, "More") { IsFramed = false },
            new IconButton(IconKind.Edit, "Edit") { IsEnabled = false }));

        yield return Section("Chip kinds", Row(
            new Chip { Text = "Outline" },
            new Chip { Text = "Solid", Kind = ChipKind.Solid },
            new Chip { Text = "Dashed", Kind = ChipKind.Dashed },
            new Chip { Text = "Selected", IsSelected = true, Count = 12 },
            new Chip { Text = "Disabled", IsEnabled = false }));

        yield return Section("Chip group",
            new ChipGroup { Items = ["All", new ChipItem("Weddings", 24), new ChipItem("Portraits", 9), "Film"], SelectedIndex = 0, Label = "Filter" },
            new ChipGroup { Items = ["RAW", "JPEG", "HEIC", "TIFF"], IsMulti = true, SelectedIndices = [0, 2], Kind = ChipKind.Dashed, Label = "Formats" });

        yield return Section("Tabs and sub-tabs",
            new Tabs { Items = ["Library", "Develop", "Export", "Settings"], DetachedLast = true },
            new SubTabs { Items = ["All", "Picks", "Rejects"] });

        yield return Section("Segmented", Narrow(new Segmented { Items = ["Day", "Week", "Month"], SelectedIndex = 1 }, 320));

        yield return Section("Link", Row(
            new Link("Privacy"),
            new Link("See all") { HasArrow = true },
            new Link("Sign in") { IsTracked = true },
            new Link("Archived") { IsEnabled = false }));
    }

    IEnumerable<View> EntrySections()
    {
        var password = new Field { Label = "Password", IsPassword = true, CanReveal = true, Text = "studio24" };
        var strength = new StrengthMeter { Score = StrengthMeter.Estimate(password.Text) };
        password.FormValueChanged += (_, _) => strength.Score = StrengthMeter.Estimate(password.Text);
        yield return Section("Field",
            Narrow(new Field { Label = "Handle", LeadingText = "@", Placeholder = "studio", IsRequired = true }),
            Narrow(new Field { Label = "Library", LeadingIcon = IconKind.Search, TrailingActionText = "RESOLVE", Text = "/Volumes/Archive" }),
            Narrow(new Stack(Tokens.Space.S8, password, strength)),
            Narrow(new Field { Label = "Notes", IsMultiline = true, MaxLength = 280, ShowCount = true, Text = "Bring the 85 mm." }),
            Narrow(new Field { Label = "Invoice", Text = "INV-0042", IsReadOnly = true }),
            Narrow(new Field { Label = "Date", Text = "31/02", Error = "Invalid date" }));

        yield return Section("Checkbox",
            new Checkbox { Label = "Web", IsChecked = true },
            new Checkbox { Label = "Print", IsIndeterminate = true },
            new Checkbox { Label = "Limit file size" },
            new Checkbox { Label = "Accept terms", IsInvalid = true },
            new Checkbox { Label = "Locked", IsChecked = true, IsEnabled = false });

        yield return Section("Radio group",
            new RadioGroup { Items = ["Original", "Long edge 2048", "Long edge 1024"], SelectedIndex = 0 },
            new RadioGroup { Items = ["sRGB", "Display P3", "Adobe RGB"], SelectedIndex = 1, IsHorizontal = true });

        yield return Section("Toggle", new Toggle { Label = "Auto-sync", IsOn = true }, new Toggle { Label = "Grid" }, new Toggle { Label = "Locked", IsEnabled = false });

        yield return Section("Slider extras",
            Narrow(new Slider { Label = "Temperature", Minimum = -100, Maximum = 100, Value = 24, Step = 1, IsCentred = true, Format = "+0;-0;0" }, 420),
            Narrow(new Slider { Label = "Grain", Minimum = 0, Maximum = 100, Value = 30, Step = 1, AxisLock = true }, 420));

        yield return Section("Numeric entry", Row(
            new NumericEntry { Label = "Copies", Value = 2, Minimum = 1, Maximum = 99 },
            new NumericEntry { Label = "Tempo", Value = 120, Minimum = 40, Maximum = 240, Unit = "BPM" },
            new NumericEntry { Label = "Opacity", Value = 0.8, Minimum = 0, Maximum = 1, Step = 0.05, Decimals = 2 }));

        yield return Section("Search box",
            Narrow(new SearchBox { Placeholder = "Search library", KeyHint = "/" }),
            Narrow(new SearchBox { Text = "portra 400" }),
            new SearchBox { IsCollapsible = true });

        yield return Section("Token field", Narrow(new TokenField
        {
            Label = "File name",
            Template = "{date}_{client}-{index}",
            Available = ["date", "client", "index", "camera", "lens"],
            Samples = new Dictionary<string, string> { ["date"] = "2026-12-05", ["client"] = "OKAFOR", ["index"] = "0042", ["camera"] = "X100", ["lens"] = "23MM" },
        }, 480));

        yield return Section("Stepper", Narrow(new Stepper { Steps = ["Package", "Date", "Brief", "Confirm"], Current = 1 }, 480));

        yield return Section("One-time code",
            new InputOTP(),
            new InputOTP { Length = 4, GroupSize = 0, Code = "12" },
            new InputOTP { Length = 6, Code = "481", IsInvalid = true });
    }
}
