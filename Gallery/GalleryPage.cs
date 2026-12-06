using StudioEli;
using Button = StudioEli.Button;
using Slider = StudioEli.Slider;
using TabBar = StudioEli.TabBar;

namespace design_system.Gallery;

/// <summary>Every STUDIO ELI control on one page, in any of the six themes.</summary>
public partial class GalleryPage : ContentPage
{
    static readonly (string Name, ThemeId Id)[] Themes =
    [
        ("Paper", ThemeId.Paper), ("Midnight", ThemeId.Midnight),
        ("Neutral light", ThemeId.NeutralLight), ("Neutral dark", ThemeId.NeutralDark),
        ("Extremo dark", ThemeId.ExtremoDark), ("Extremo light", ThemeId.ExtremoLight),
    ];

    readonly ToastHost _toasts = new();
    readonly BottomSheet _sheet = new() { Title = "Add to playlist" };
    readonly VerticalStackLayout _accentRow = new() { Spacing = Tokens.Space.S14 };
    readonly List<Chip> _themeChips = [];
    ThemeId _theme = Theme.Current.Theme;
    string? _accent;

    public GalleryPage()
    {
        var stack = new VerticalStackLayout
        {
            Spacing = Tokens.Space.S40,
            Padding = new Thickness(Tokens.Space.S22, Tokens.Space.S32),
            MaximumWidthRequest = 760,
        };

        stack.Add(Header());
        foreach (var section in Core().Concat(Extremo()).Concat(InputSections()).Concat(DisplaySections())) stack.Add(section);

        _sheet.Child = new VerticalStackLayout
        {
            Children =
            {
                new SheetRow("New playlist", () => _sheet.IsOpen = false),
                new SheetRow("Road Mix", () => _sheet.IsOpen = false),
            },
        };

        var scroller = new ScrollView { Content = stack };
        var root = new Grid { Children = { new Box(Tokens.Key.Bg), scroller, _toasts, _sheet } };
        foreach (var overlay in InputOverlays().Concat(DisplayOverlays())) root.Add(overlay);
        Content = root;
        Theme.Changed += (_, _) => BackgroundColor = Theme.Current.Bg;
        ApplyTheme();
    }

    // ------------------------------------------------------------------ theme

    View Header()
    {
        var themes = Row();
        foreach (var (name, id) in Themes)
        {
            var chip = new Chip { Text = name };
            chip.Clicked += (_, _) =>
            {
                _theme = id;
                _accent = null;
                ApplyTheme();
            };
            _themeChips.Add(chip);
            themes.Add(chip);
        }

        return new VerticalStackLayout { Spacing = Tokens.Space.S24, Children = { Section("Theme", themes), _accentRow } };
    }

    void ApplyTheme()
    {
        Color? accent = _accent is null ? null : new Palette(_theme)[_accent];
        Theme.Apply(_theme, accent);
        for (var i = 0; i < Themes.Length; i++) _themeChips[i].IsSelected = Themes[i].Id == _theme;

        // The person picks the accent in the Paper and Extremo families. Neutral has one.
        (string Name, string? Key)[] accents = Theme.Current.Theme switch
        {
            ThemeId.Paper or ThemeId.Midnight =>
            [
                ("Signal", null), ("Circuit", Tokens.Key.AccentCircuit), ("Acid", Tokens.Key.AccentAcid),
                ("Amber", Tokens.Key.AccentAmber), ("Flare", Tokens.Key.AccentFlare), ("Ultra", Tokens.Key.AccentUltra),
            ],
            ThemeId.ExtremoDark or ThemeId.ExtremoLight =>
            [
                ("Default", null), ("Volt", Tokens.Key.AccentExVolt), ("Signal", Tokens.Key.AccentExSignal), ("Flare", Tokens.Key.AccentExFlare),
            ],
            _ => [],
        };
        _accentRow.Clear();
        if (accents.Length == 0) return;
        var row = Row();
        foreach (var (name, key) in accents)
        {
            var chip = new Chip { Text = name, IsSelected = key == _accent };
            chip.Clicked += (_, _) =>
            {
                _accent = key;
                ApplyTheme();
            };
            row.Add(chip);
        }
        _accentRow.Add(Caption("Accent"));
        _accentRow.Add(row);
    }

    // ------------------------------------------------------------------ shared core

    IEnumerable<View> Core()
    {
        var disabled = new Button { Text = "Sold out", IsEnabled = false };
        yield return Section("Button",
            Row(new Button { Text = "Book a sitting", Kind = ButtonKind.Primary }, new Button { Text = "Details" }),
            Row(new Button { Text = "Export", Density = Density.Compact }, disabled));

        var chips = new[] { "All", "Weddings", "Portraits", "Film" }.Select(t => new Chip { Text = t }).ToList();
        chips[0].IsSelected = true;
        foreach (var chip in chips)
            chip.Clicked += (s, _) => chips.ForEach(c => c.IsSelected = c == s);
        yield return Section("Chip", Row([.. chips]));

        yield return Section("Field",
            new Field { Label = "Email", Placeholder = "NAME@STUDIO.COM", Keyboard = Keyboard.Email, MaximumWidthRequest = 300, HorizontalOptions = LayoutOptions.Start },
            new Field { Label = "Date", Text = "31/02", Error = "Invalid date", MaximumWidthRequest = 300, HorizontalOptions = LayoutOptions.Start });

        yield return Section("Toggle", new Toggle { Label = "Auto-sync", IsOn = true }, new Toggle { Label = "Grid" });

        yield return Section("Slider",
            new Slider { Label = "Exposure", Minimum = -2, Maximum = 2, Value = .62, MaximumWidthRequest = 420, HorizontalOptions = LayoutOptions.Start },
            new Slider { Label = "Contrast", Minimum = -100, Maximum = 100, Value = -18, Step = 1, Format = "+0;-0;0", Density = Density.Compact, MaximumWidthRequest = 420, HorizontalOptions = LayoutOptions.Start });

        yield return Section("Tabs", new Tabs { Items = ["Library", "Develop", "Export"] });

        yield return Section("Status chip", Row(
            new StatusChip { Text = "Live", Status = Status.Live, Pulses = true },
            new StatusChip { Text = "Indexing", Status = Status.Pending },
            new StatusChip { Text = "Offline", Status = Status.Warn },
            new StatusChip { Text = "Failed", Status = Status.Error }));

        yield return Section("Media tile", Row(
            new MediaTile { Index = "C-01", WidthRequest = 220 },
            new MediaTile { Index = "S-02", IsVideo = true, WidthRequest = 220 }));

        var send = new Button { Text = "Send to studio" };
        send.Clicked += (_, _) => _toasts.Show("Sent to studio", ToastKind.Info, "Undo");
        var export = new Button { Text = "Export" };
        export.Clicked += (_, _) => _toasts.Show("Export failed", ToastKind.Error, "Retry");
        yield return Section("Toast", Row(send, export));

        yield return Section("Signal field", new SignalField
        {
            Title = "Nothing here yet",
            Meta = "0 photos",
            Action = new Button { Text = "Upload", Density = Density.Compact },
            HeightRequest = 200,
            MaximumWidthRequest = 420,
            HorizontalOptions = LayoutOptions.Start,
        });
    }

    // ------------------------------------------------------------------ Extremo

    IEnumerable<View> Extremo()
    {
        yield return Section("Slab", new Slab { Eyebrow = "01 / Browse", Title = "Library" });

        var seeAll = new SectionMarker { Index = "02", Label = "Recently played", ActionText = "See all ▸" };
        seeAll.ActionClicked += (_, _) => _toasts.Show("Recently played");
        yield return Section("Section marker", new SectionMarker { Index = "01", Label = "What it does", Code = "S-001" }, seeAll);

        yield return Section("Hazard stripe", new HazardStripe(), new HazardStripe { Kind = HazardKind.Hot });

        yield return Section("Corner brackets", new CornerBrackets
        {
            Child = new Box(Tokens.Key.Surface) { WidthRequest = 200, HeightRequest = 120 },
            HorizontalOptions = LayoutOptions.Start,
        });

        yield return Section("Album tile", Row(
            new AlbumTile { Title = "Midnight Tapes", Meta = "Orbit · 2024", Code = "A-001", Numeral = "01", WidthRequest = 150 },
            new AlbumTile { Title = "Low Light", Meta = "Orbit · 2023", Code = "A-002", Numeral = "02", Badge = "Ambient", WidthRequest = 150 }));

        var rows = new List<TrackRow>
        {
            new() { Code = "T-101", Title = "Static Bloom", Subtitle = "Orbit · 3:42", Duration = "3:42" },
            new() { Code = "T-102", Title = "Low Light", Subtitle = "Orbit · 4:05", Duration = "4:05", IsCurrent = true, IsPlaying = true },
            new() { Code = "T-103", Title = "Night Bus", Subtitle = "Orbit · 2:58", Duration = "2:58", Badge = "FLAC", HasGrip = true, HasEdit = true, HasMore = true },
        };
        foreach (var row in rows)
            row.Clicked += (s, _) => rows.ForEach(r => { r.IsCurrent = r == s; r.IsPlaying = r == s; });
        yield return Section("Track row", new VerticalStackLayout { Children = { rows[0], rows[1], rows[2] } });

        yield return Section("Segmented", new Segmented { Items = ["Albums", "Songs", "Videos"], MaximumWidthRequest = 320, HorizontalOptions = LayoutOptions.Start });

        yield return Section("Stat grid", new StatGrid
        {
            Items = [new("Plays", "1,204", "+12"), new("Albums", "86", "+2"), new("Hours", "312", "+9")],
        });

        yield return Section("Tab bar", new TabBar
        {
            Items = [new(IconKind.Home, "Home"), new(IconKind.Library, "Library"), new(IconKind.Search, "Search"), new(IconKind.Queue, "Queue")],
            MaximumWidthRequest = 390,
            HorizontalOptions = LayoutOptions.Start,
        });

        var play = new TransportButton { Icon = IconKind.Play, Size = 64, IsFilled = true };
        play.Clicked += (_, _) =>
        {
            play.IsPlaying = !play.IsPlaying;
            play.Icon = play.IsPlaying ? IconKind.Pause : IconKind.Play;
        };
        var shuffle = new TransportButton { Icon = IconKind.Shuffle, IsActive = true };
        shuffle.Clicked += (_, _) => shuffle.IsActive = !shuffle.IsActive;
        yield return Section("Transport button", new HorizontalStackLayout
        {
            Spacing = 13,
            Children = { shuffle, new TransportButton { Icon = IconKind.Prev, Size = 48 }, play, new TransportButton { Icon = IconKind.Next, Size = 48 }, new TransportButton { Icon = IconKind.Repeat } },
        });

        var open = new Button { Text = "Add to playlist" };
        open.Clicked += (_, _) => _sheet.IsOpen = true;
        yield return Section("Bottom sheet", open);

        var icons = Row();
        foreach (var kind in Enum.GetValues<IconKind>()) icons.Add(new Icon(kind) { Margin = new Thickness(0, 0, Tokens.Space.S16, Tokens.Space.S16) });
        yield return Section("Icons", icons);
    }

    // ------------------------------------------------------------------ layout

    static TextBlock Caption(string text) => new(Tokens.Text.ExLabel, Tokens.Key.InkFaint, text);

    static View Section(string caption, params View[] content)
    {
        var stack = new VerticalStackLayout { Spacing = Tokens.Space.S14 };
        stack.Add(Caption(caption));
        foreach (var view in content) stack.Add(view);
        return stack;
    }

    static FlexLayout Row(params View[] children)
    {
        var row = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Center, Margin = new Thickness(0, 0, -Tokens.Space.S12, -Tokens.Space.S12) };
        row.ChildAdded += (_, e) =>
        {
            if (e.Element is View { Margin.IsEmpty: true } view) view.Margin = new Thickness(0, 0, Tokens.Space.S12, Tokens.Space.S12);
        };
        foreach (var child in children) row.Add(child);
        return row;
    }
}
