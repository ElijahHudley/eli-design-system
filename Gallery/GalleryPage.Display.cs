using StudioEli;
using Button = StudioEli.Button;

namespace design_system.Gallery;

public partial class GalleryPage
{
    /// <summary>Gallery sections, one per control, built with Section(caption, views) and Row(views).</summary>
    IEnumerable<View> DisplaySections() => CoreDisplay().Concat(MotifSections()).Concat(PatternSections()).Concat(MediaSections()).Concat(ChartSections());

    readonly Drawer _drawer = new();
    readonly Lightbox _lightbox = new();
    readonly NowPlaying _nowPlaying = new()
    {
        Title = "Midnight Tapes", Artist = "Orbit", Album = "Low Light", Code = "T-101", Numeral = "01", UpNext = "Low Light · Orbit",
    };

    /// <summary>Full-page overlay hosts these sections need; added last to the page's root grid.</summary>
    IEnumerable<View> DisplayOverlays()
    {
        yield return _drawer;
        yield return _lightbox;
        yield return _nowPlaying;
    }

    // ------------------------------------------------------------------ core display and data

    sealed record Shot(string Code, string Title, string Camera, int Rating, string Status, TimeSpan Exposure);

    static readonly string[] Cameras = ["X-H2S", "A7 IV", "R5", "Z8"];
    static readonly string[] Statuses = ["Synced", "Pending", "Offline", "Failed"];

    static List<Shot> Shots(int count) =>
    [
        .. Enumerable.Range(1, count).Select(i => new Shot(
            $"W-{i:0000}", $"DSCF{4100 + i}.RAF", Cameras[i % Cameras.Length], i * 7 % 6, Statuses[i * 13 % 17 == 0 ? 3 : i % 5 == 0 ? 1 : 0],
            TimeSpan.FromMilliseconds(1000.0 / (60 + i % 8 * 60)))),
    ];

    IEnumerable<View> CoreDisplay()
    {
        var rating = new StarRating { Value = 3, IsEditable = true, StarSize = 16 };
        var ratingValue = Caption("3 stars");
        rating.ValueChanged += (_, v) => ratingValue.Text = $"{v} stars";
        yield return Section("Star rating · flag · label",
            Row(new StarRating { Value = 4 }, new StarRating { Value = 0 }, rating, ratingValue),
            Row(new FlagBadge { Flag = Flag.Pick }, new FlagBadge { Flag = Flag.Reject },
                new LabelSquare { Label = ColorLabel.Red }, new LabelSquare { Label = ColorLabel.Yellow }, new LabelSquare { Label = ColorLabel.Green },
                new LabelSquare { Label = ColorLabel.Blue }, new LabelSquare { Label = ColorLabel.Purple }));

        yield return Section("Badge",
            Row(new Badge { Count = 3 }, new Badge { Count = 12, Kind = BadgeKind.Outline }, new Badge { Count = 4, Tone = BadgeTone.Hot },
                new Badge { Count = 140 }, new Badge { Count = 7, Tone = BadgeTone.Ink }));

        yield return Section("Avatar",
            Row(new Avatar { Initials = "E", Name = "Eli", Size = 24 }, new Avatar { Initials = "MR", Name = "Maya Ruiz" },
                new Avatar { Initials = "JK", Name = "Jun Kato", Size = 40 }, new Avatar { Initials = "AO", Name = "Ada Okafor", Size = 64 }));

        yield return Section("Skeleton",
            new Grid
            {
                ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)],
                ColumnSpacing = Tokens.Space.S12,
                Children =
                {
                    new Skeleton { Shape = SkeletonShape.Square, HeightRequest = 40 },
                    Column(1, new VerticalStackLayout
                    {
                        Spacing = Tokens.Space.S8,
                        Children = { new Skeleton { Shape = SkeletonShape.Line, WidthRequest = 220, HorizontalOptions = LayoutOptions.Start }, new Skeleton { Shape = SkeletonShape.Line } },
                    }),
                },
            },
            new Skeleton { HeightRequest = 96 });

        var empty = new EmptyState { Count = "0", Title = "No requests", CountLine = "0 of 412 bookings", ActionText = "Share booking link" };
        empty.ActionClicked += (_, _) => _toasts.Show("Link copied");
        yield return Section("Empty state", new Panel { Content = empty });

        var upload = new Progress { Value = .35, Label = "Upload" };
        // The countdown starts on a press, so opening the Gallery never fires its retry.
        var countdown = new Progress { Mode = ProgressMode.Determinate, Value = 1, Label = "Retry", CountdownDuration = TimeSpan.FromSeconds(8) };
        var countdownCaption = Caption("Retry countdown idle");
        countdown.Completed += (_, _) =>
        {
            countdownCaption.Text = "Retried";
            _toasts.Show("Retrying upload");
        };
        var restart = new Button { Text = "Start countdown", Density = Density.Compact };
        restart.Clicked += (_, _) =>
        {
            if (countdown.Mode == ProgressMode.Countdown) countdown.Restart();
            else countdown.Mode = ProgressMode.Countdown;
            countdownCaption.Text = "Retrying in 8 s";
        };
        var step = new Button { Text = "+ 15%", Density = Density.Compact };
        step.Clicked += (_, _) => upload.Value = upload.Value >= 1 ? 0 : Math.Min(1, upload.Value + .15);
        yield return Section("Progress · spinner",
            Row(Caption("Determinate"), step), upload,
            Caption("Indeterminate"), new Progress { Mode = ProgressMode.Indeterminate, IsStrong = true, Label = "Indexing" },
            Row(countdownCaption, restart), countdown,
            Row(new Spinner(), Caption("Indexing 1,204 frames"), new Spinner { Size = 16 }, new Spinner { IsRunning = false }));

        yield return Section("Disclosure · accordion",
            new Disclosure
            {
                Title = "Export settings",
                Meta = "JPG · 4096",
                IsExpanded = true,
                Child = new KeyValueList { Items = [new("Format", "JPG · sRGB"), new("Long edge", "4096 px"), new("Quality", "92")] },
            },
            new Accordion
            {
                Sections =
                [
                    new Disclosure { Title = "Camera", Meta = "X-H2S", Child = Caption("Fujifilm X-H2S · XF 56mm F1.2") },
                    new Disclosure { Title = "Exposure", Meta = "1/250", Child = Caption("1/250 s · f/2.8 · ISO 400") },
                    new Disclosure { Title = "Location", Child = Caption("Studio B · Chicago") },
                ],
            });

        var selected = new ListRow { Code = "01", Title = "Portrait — Nov 18", Meta = "W-021 · Studio B · 48 frames", Value = "4.2 GB", IsSelected = true, HasChevron = true };
        var rows = new[]
        {
            selected,
            new ListRow { Code = "02", Title = "On location — Nov 12", Meta = "W-024 · 112 frames", Value = "9.8 GB", HasChevron = true },
            new ListRow { Leading = new Avatar { Initials = "MR", Name = "Maya Ruiz", Size = 24 }, Title = "Maya Ruiz", Meta = "Editorial · 3 bookings", Trailing = new Badge { Count = 2 } },
            new ListRow { Code = "04", Title = "Campaign — Oct 30", Value = "12:04", Density = Density.Compact },
        };
        foreach (var row in rows) row.Clicked += (s, _) => { foreach (var r in rows) r.IsSelected = r == s; };
        yield return Section("List row", new VerticalStackLayout { Children = { rows[0], rows[1], rows[2], rows[3] } });

        yield return Section("Key value list",
            new KeyValueList
            {
                Items =
                [
                    new("Frames", "20 edited"), new("Turnaround", "5 days"), new("Usage", "Personal · social"),
                    new("Status", "Synced", Tokens.Key.StatusLiveText),
                ],
            },
            new KeyValueList { IsStacked = true, MaximumWidthRequest = 240, HorizontalOptions = LayoutOptions.Start, Items = [new("Client", "Maya Ruiz"), new("Shoot", "W-021 · Studio B")] });

        var tableCaption = Caption("5,000 rows · none selected");
        var table = new DataTable
        {
            HeightRequest = 320,
            Columns =
            [
                new() { Header = "Frame", Text = o => ((Shot)o).Code, Width = new GridLength(88), MinWidth = 88, SortKey = o => ((Shot)o).Code },
                new() { Header = "File", Text = o => ((Shot)o).Title, MinWidth = 140, Priority = 1, SortKey = o => ((Shot)o).Title },
                new() { Header = "Camera", Text = o => ((Shot)o).Camera, Width = new GridLength(80), MinWidth = 80, Priority = 3 },
                new() { Header = "Rating", Text = o => $"{((Shot)o).Rating} / 5", Width = new GridLength(64), MinWidth = 64, Priority = 2, Alignment = TextAlignment.End, SortKey = o => ((Shot)o).Rating },
                new()
                {
                    Header = "Status", Text = o => ((Shot)o).Status, Width = new GridLength(80), MinWidth = 80, Priority = 1,
                    Tone = o => ((Shot)o).Status switch { "Failed" => Tokens.Key.StatusErrorText, "Pending" => Tokens.Key.StatusWarnText, _ => null },
                },
            ],
            ItemsSource = Shots(5000),
        };
        table.SelectionChanged += (_, item) => tableCaption.Text = item is Shot f ? $"5,000 rows · {f.Code} selected" : "5,000 rows · none selected";
        yield return Section("Data table", tableCaption, table);

        var card = new Card { Code = "P-02", Title = "Editorial", Meta = "Brand · lookbook", Badge = "Popular", IsInteractive = true, Child = new KeyValueList { Items = [new("Frames", "60 edited"), new("Turnaround", "10 days")] } };
        card.Clicked += (_, _) => card.IsSelected = !card.IsSelected;
        yield return Section("Card",
            new Grid
            {
                ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)],
                ColumnSpacing = Tokens.Space.S12,
                Children =
                {
                    new Card { Code = "P-01", Title = "Portrait", Meta = "Individual · couple", Child = new KeyValueList { Items = [new("Frames", "20 edited"), new("Turnaround", "5 days")] } },
                    Column(1, card),
                },
            });

        yield return Section("Header bar",
            new HeaderBar { Text = "Export queue", Value = "4 jobs" },
            new HeaderBar { Text = "Now syncing", Value = "12 / 48", IsAccent = true });

        yield return Section("KPI tile",
            new Grid
            {
                ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star), new(GridLength.Star)],
                ColumnSpacing = Tokens.Space.S12,
                Children =
                {
                    new KpiTile { Label = "Bookings", Value = "38", Delta = "+12% vs Oct", Trend = Trend.Up },
                    Column(1, new KpiTile { Label = "Response", Value = "4.2", Unit = "h", Delta = "+0.8 h", Trend = Trend.Up, IsUpGood = false }),
                    Column(2, new KpiTile { Label = "Storage", Value = "1.8", Unit = "TB", Delta = "No change", Trend = Trend.Flat }),
                },
            });

        var retry = new Alert { Status = Status.Error, Title = "Export failed", Message = "W-021 · 3 of 48 frames", ActionText = "Retry", IsDismissible = true };
        retry.ActionClicked += (_, _) => _toasts.Show("Retrying export");
        yield return Section("Alert · banner",
            retry,
            new Alert { Status = Status.Warn, StatusText = "Indexing", Title = "Library is indexing", Message = "1,204 of 5,000 frames" },
            new Alert { Status = Status.Live, StatusText = "Synced", Title = "All frames uploaded" },
            new Banner { Status = Status.Pending, StatusText = "Offline", Title = "Changes will sync when you reconnect", ActionText = "Retry" });

        var crumbCaption = Caption("Requests");
        var crumbs = new Breadcrumb { Items = ["Bookings", "Requests", "Maya Ruiz"] };
        crumbs.ItemClicked += (_, i) => crumbCaption.Text = $"Back to {crumbs.Items![i]}";
        yield return Section("Breadcrumb",
            crumbs, crumbCaption,
            new Breadcrumb { Items = ["Library", "2025", "November", "W-021 Studio B", "DSCF4121"] });

        var pages = new Pagination { PageCount = 12, Page = 3 };
        yield return Section("Pagination", pages, new Pagination { PageCount = 4, Page = 1, ShowsNumbers = false });

        var dropCaption = Caption("Nothing dropped");
        var drop = new FileDrop { Title = "Drop raw files", Meta = "CR3 · ARW · RAF · up to 2 GB" };
        drop.Dropped += (_, _) => dropCaption.Text = "Dropped";
        drop.BrowseClicked += (_, _) => _toasts.Show("Browse");
        yield return Section("File drop", drop, dropCaption);

        var swatches = new List<AccentSwatch>();
        foreach (var (name, key) in new[] { ("Signal", Tokens.Key.AccentSignal), ("Circuit", Tokens.Key.AccentCircuit), ("Acid", Tokens.Key.AccentAcid), ("Amber", Tokens.Key.AccentAmber), ("Flare", Tokens.Key.AccentFlare), ("Ultra", Tokens.Key.AccentUltra) })
        {
            var swatch = new AccentSwatch { Name = name, Color = Theme.Current[key], IsSelected = swatches.Count == 0 };
            swatch.Clicked += (_, _) => { foreach (var s in swatches) s.IsSelected = s == swatch; };
            swatches.Add(swatch);
        }
        yield return Section("Accent swatch", Row([.. swatches]));

        yield return Section("Code block",
            new CodeBlock
            {
                FileName = "MauiProgram.cs",
                Code = "// Register the themes and fonts\nbuilder.UseStudioEli(theme: ThemeId.Paper);\nvar label = \"STUDIO ELI\";\nreturn builder.Build();",
            },
            new CodeBlock
            {
                FileName = "export.json",
                IsDiff = true,
                Code = "  \"format\": \"jpg\",\n-  \"quality\": 85,\n+  \"quality\": 92,\n+  \"longEdge\": 4096,\n  \"colour\": \"srgb\"",
            });

        var carousel = new Carousel
        {
            StripHeight = 170,
            ItemsSource = Enumerable.Range(1, 12).Select(i => $"C-{i:00}").ToList(),
            ItemTemplate = new DataTemplate(() =>
            {
                var tile = new MediaTile { WidthRequest = 220, HeightRequest = 160 };
                tile.SetBinding(MediaTile.IndexProperty, ".");
                return tile;
            }),
        };
        var auto = new Chip { Text = "Autoplay", TogglesOnClick = true };
        auto.Clicked += (_, _) => carousel.IsAutoPlaying = auto.IsSelected;
        yield return Section("Carousel", carousel, auto);
    }

    // ------------------------------------------------------------------ motifs

    IEnumerable<View> MotifSections()
    {
        yield return Section("Artwork stack",
            Row(
                new ArtworkStack { Code = "A-001", Numeral = "01", WidthRequest = 120 },
                new ArtworkStack { Code = "A-014", Numeral = "14", WedgeSize = 30, NumeralSize = 80, WidthRequest = 160 },
                new ArtworkStack { Code = "V-003", AspectRatio = 16d / 9, HasWedge = false, WidthRequest = 200 }));

        yield return Section("Scanlines · grain",
            Row(
                new Grid { WidthRequest = 220, HeightRequest = 120, Children = { new ArtworkStack { Code = "S-07", HasWedge = false, AspectRatio = 220d / 120 }, new Scanlines { Intensity = .07 } } },
                new Grid { WidthRequest = 220, HeightRequest = 120, Children = { new ArtworkStack { Code = "S-11", Numeral = "11", AspectRatio = 220d / 120 }, new Grain { Amount = .06 } } }));

        yield return Section("Construction grid", new Panel { HeightRequest = 156, Content = new ConstructionGrid() });

        var floor = new PerspectiveGrid { HeightRequest = 220 };
        var still = new Chip { Text = "Animate", IsSelected = true, TogglesOnClick = true };
        still.Clicked += (_, _) => floor.IsAnimated = still.IsSelected;
        yield return Section("Perspective grid", new Panel { FillInk = Tokens.Key.Bg, Content = floor }, still);
    }

    // ------------------------------------------------------------------ patterns

    IEnumerable<View> PatternSections()
    {
        var menu = DisplayParts.IconSquare(IconKind.Library, 32, "Menu", () => _drawer.IsOpen = true);
        yield return Section("App bar",
            new AppBar { Title = "Library", Subtitle = "Test.eliphoto · 248", Leading = menu, Actions = [DisplayParts.IconSquare(IconKind.Search, 32, "Search", () => _toasts.Show("Search")), DisplayParts.IconSquare(IconKind.More, 32, "More", () => _toasts.Show("More"))] },
            new AppBar { Title = "All photographs", Subtitle = "Test.eliphoto · 248", IsLargeTitle = true, Actions = [DisplayParts.IconSquare(IconKind.Settings, 32, "Filter", () => _toasts.Show("Filter"))] });

        _drawer.Header = new TextBlock(Tokens.Text.Section, null, "Studio Eli");
        var drawerItems = SidebarItems();
        var drawerSidebar = new Sidebar { Items = drawerItems, SelectedItem = drawerItems[0], IsEmbedded = true };
        drawerSidebar.SelectionChanged += (_, item) => { _toasts.Show(item?.Label ?? ""); _drawer.IsOpen = false; };
        _drawer.Child = drawerSidebar;
        var openDrawer = new Button { Text = "Open drawer" };
        openDrawer.Clicked += (_, _) => _drawer.IsOpen = true;
        yield return Section("Drawer", openDrawer);

        var mode = new ModeBar
        {
            Items = [new("Library", "01", IconKind.Albums), new("Edit", "02", IconKind.Settings), new("Export", "03", IconKind.Download)],
        };
        var modeCaption = Caption("Library");
        mode.SelectionChanged += (_, i) => modeCaption.Text = mode.Items![i].Label;
        yield return Section("Mode bar", mode, modeCaption);

        var dock = new CtaDock { Text = "Export", Summary = "3 selected · 42 MB", SecondaryText = "Clear" };
        dock.Clicked += (_, _) => _toasts.Show("Exporting 3 frames");
        var band = new CtaBand { Text = "Book a sitting." };
        band.Clicked += (_, _) => _toasts.Show("Booking");
        yield return Section("CTA dock · band", new Panel { Content = dock }, new CtaDock { Text = "Request this sitting" }, band);

        var route = new RouteBar();
        var load = new Button { Text = "Load route", Density = Density.Compact };
        var done = new Button { Text = "Finish", Density = Density.Compact };
        load.Clicked += (_, _) => route.Start();
        done.Clicked += (_, _) => route.Finish();
        var beam = new Beam();
        var confirm = new Button { Text = "Confirm", Kind = ButtonKind.Primary };
        var beamHost = new Grid { HorizontalOptions = LayoutOptions.Start, Children = { confirm, beam } };
        confirm.Clicked += (_, _) => beam.Fire();
        yield return Section("Route bar · beam", new Panel { HeightRequest = 40, Content = route }, Row(load, done), beamHost);

        var sidebar = new Sidebar
        {
            Header = new VerticalStackLayout { Children = { new TextBlock(Tokens.Text.Section, null, "Studio Eli"), new TextBlock(Tokens.Text.Meta, Tokens.Key.InkFaint, "Studio engine") } },
            Items = SidebarItems(),
            Footer = new ListRow { Leading = new Avatar { Initials = "E", Name = "Eli", Size = 24 }, Title = "Eli", Meta = "Owner", Density = Density.Comfortable },
        };
        sidebar.SelectedItem = sidebar.Items![3].Children![1];
        var rail = new Sidebar { Items = SidebarItems(), IsRail = true };
        rail.SelectedItem = rail.Items![0];
        yield return Section("Sidebar · rail",
            new Panel { HeightRequest = 440, Content = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = Tokens.Space.S12, Children = { sidebar, Column(1, rail) } } });

        var search = new Panel { WidthRequest = 160, HeightRequest = 28, Content = new TextBlock(Tokens.Text.Meta, Tokens.Key.InkFaint, "Search") { VerticalOptions = LayoutOptions.Center, Margin = new Thickness(Tokens.Space.S8, 0) } };
        yield return Section("Desktop top bar · title strip",
            new DesktopTopBar { Trail = "Bookings · Requests", Title = "Requests", Center = search, Trailing = [new StatusChip { Text = "Synced", Status = Status.Live }] },
            new TitleStrip { Title = "Extremo · Library", LeadingInset = 72, Trailing = new TextBlock(Tokens.Text.ExMeta, Tokens.Key.InkMuted, "12:04") });

        var shell = new PanelShell
        {
            HeightRequest = 260,
            Left = new VerticalStackLayout { Padding = Tokens.Space.S12, Children = { new HeaderBar { Text = "Folders" }, new ListRow { Title = "W-021 Studio B", Density = Density.Compact, IsSelected = true }, new ListRow { Title = "W-024 On location", Density = Density.Compact } } },
            Main = new EmptyState { Count = "0", Title = "No frame selected" },
            Right = new VerticalStackLayout { Padding = Tokens.Space.S12, Children = { new HeaderBar { Text = "Info" }, new KeyValueList { Items = [new("Camera", "X-H2S"), new("Lens", "56 mm")] } } },
            Bottom = new Filmstrip { ItemsSource = Photos(40) },
        };
        var shellCaption = Caption("Panels fold below 1024 and 720");
        shell.PanelsChanged += (_, _) => shellCaption.Text = $"Left {(shell.ShowsLeft ? "shown" : "folded")} · right {(shell.ShowsRight ? "shown" : "folded")}";
        yield return Section("Panel shell", new Panel { Content = shell }, shellCaption);

        var photos = Photos(5000);
        var grid = new MediaGrid { ItemsSource = photos, HeightRequest = 420, MinTileWidth = 120 };
        grid.ItemClicked += (_, item) => { if (item is MediaItem m) _lightbox.Show(photos.IndexOf(m) % 12); };
        _lightbox.Captions = [.. Enumerable.Range(1, 12).Select(i => $"W-021 · DSCF{4100 + i} · 1/250 F2.8")];
        yield return Section("Media grid · 5,000 frames", grid);

        var strip = new Filmstrip { ItemsSource = Photos(200) };
        var stripCaption = Caption("No frame");
        strip.SelectionChanged += (_, item) => stripCaption.Text = (item as MediaItem)?.Index ?? "No frame";
        yield return Section("Filmstrip", new Panel { Content = strip }, stripCaption);

        var openLightbox = new Button { Text = "Open lightbox" };
        openLightbox.Clicked += (_, _) => _lightbox.Show(2);
        yield return Section("Lightbox", openLightbox);

        yield return Section("Media tile variants",
            Row(
                new MediaTile { Index = "C-01", Rating = 4, Flag = Flag.Pick, Label = ColorLabel.Red, WidthRequest = 150, AspectRatio = 1 },
                new MediaTile { Index = "C-02", Rating = 2, Flag = Flag.Reject, WidthRequest = 150, AspectRatio = 1 },
                new MediaTile { Index = "C-03", Label = ColorLabel.Green, IsSelected = true, WidthRequest = 150, AspectRatio = 1 }),
            Row(
                new MediaTile { Variant = MediaVariant.Album, Title = "Midnight Tapes", Meta = "Orbit · 2024", Code = "A-001", Numeral = "01", Badge = "Ambient", WidthRequest = 150 },
                new MediaTile { Variant = MediaVariant.Video, Title = "Studio B — BTS", Meta = "Film · 2025", Code = "V-003", Duration = "4:12", WidthRequest = 240 }),
            new MediaTile { Variant = MediaVariant.Mix, Title = "Late shift", Meta = "Because you played Low Light and three other night records", Code = "M-07", Numeral = "07" },
            new MediaTile { Variant = MediaVariant.Youtube, Title = "Low Light (live)", Meta = "Orbit · 1.2M views", Code = "Y-112", Numeral = "12", Badge = "YouTube" });

        var clip = new LoopClip { Index = "L-04", Progress = .4, Description = "Studio B lighting loop" };
        var hero = new VideoHero { Eyebrow = "Films · 2025", Title = "Light for architecture.", Action = new Button { Text = "Watch the film", Kind = ButtonKind.Primary } };
        hero.Loop.Index = "F-08";
        yield return Section("Loop clip · video hero", Row(new ContentView { WidthRequest = 280, Content = clip }), hero);

        var categories = new CategoryStrip { Items = ["Portrait", "Editorial", "Campaign", "Architecture", "Documentary"] };
        categories.ItemClicked += (_, i) => _toasts.Show(categories.Items![i]);
        yield return Section("Category strip", categories);

        var collection = new CollectionCard { Code = "C-03", Title = "Studio B", Meta = "48 frames · 2025", Numeral = "03" };
        collection.Clicked += (_, _) => _toasts.Show("Studio B");
        yield return Section("Collection card",
            new Grid
            {
                ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)],
                ColumnSpacing = Tokens.Space.S12,
                Children = { collection, Column(1, new CollectionCard { Code = "C-04", Title = "On location", Meta = "112 frames · 2025", Numeral = "04" }) },
            });

        var editorial = new PackageCard
        {
            Code = "P-02", Title = "Editorial", Meta = "Brand · lookbook", Price = "$ 2,800", Unit = "/ day", Badge = "Popular", IsFeatured = true,
            Terms = [new("Frames", "60 edited"), new("Turnaround", "10 days"), new("Usage", "Commercial · print")],
            Inclusions = ["Studio + crew", "8 hr session", "Retouching included"], ActionText = "Book Editorial",
        };
        editorial.ActionClicked += (_, _) => _toasts.Show("Booking Editorial");
        yield return Section("Package card",
            new Grid
            {
                ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)],
                ColumnSpacing = Tokens.Space.S12,
                Children =
                {
                    new PackageCard
                    {
                        Code = "P-01", Title = "Portrait", Meta = "Individual · couple", Price = "$ 750", Unit = "/ session",
                        Terms = [new("Frames", "20 edited"), new("Turnaround", "5 days")], Inclusions = ["Studio or location", "1 hr session"], ActionText = "Book Portrait",
                    },
                    Column(1, editorial),
                },
            });

        yield return Section("Journal card",
            new JournalCard { Format = JournalLayout.Feature, Badge = "Latest", Meta = "/ 08 · Journal · 2025.10.02 · 6 min", Title = "On light for architecture." },
            new VerticalStackLayout
            {
                Children =
                {
                    new JournalCard { Meta = "/ 07 · Studio · 2025.09.18 · 4 min", Title = "Releasing SS24 — the process." },
                    new JournalCard { Meta = "/ 06 · Gear · 2025.08.28 · 3 min", Title = "Notes on the 85mm." },
                },
            });

        yield return Section("Process spine",
            new ProcessSpine
            {
                Steps =
                [
                    new("Inquiry", "Scope, location, references. A short call or email."),
                    new("Proposal", "A fixed quote, timeline and moodboard."),
                    new("Shoot", "Studio or on location. Live selects on set."),
                    new("Delivery", "Edited frames in the client portal."),
                ],
            });

        var pipeline = new PipelineRail { Steps = ["Package", "Date", "Brief"], Current = 1 };
        var next = new Button { Text = "Next step", Density = Density.Compact };
        next.Clicked += (_, _) => pipeline.Current = Math.Min(2, pipeline.Current + 1);
        yield return Section("Pipeline rail", pipeline, next);

        var options = new List<SessionOption> { new("Portrait", "$ 750"), new("Editorial", "$ 2,800"), new("Campaign", "$ 10K+") };
        var start = DateTime.Today;
        var picker = new SessionPicker { Options = options, SelectedOption = options[0], Days = [.. Enumerable.Range(1, 10).Select(i => start.AddDays(i))] };
        picker.SelectedDay = picker.Days![0];
        yield return Section("Session picker", picker);

        yield return Section("Feature cell",
            new Grid
            {
                ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)],
                Children =
                {
                    new FeatureCell { Code = "F-01", Title = "Cull fast", Body = "Pick, reject and rate with one hand." },
                    Column(1, new FeatureCell { Code = "F-02", Title = "Grade once", Body = "Presets travel with the frame.", Icon = IconKind.Settings }),
                },
            });

        var saved = new ConfirmMark { Text = "Saved" };
        var save = new Button { Text = "Save", Density = Density.Compact };
        save.Clicked += (_, _) => saved.IsComplete = !saved.IsComplete;
        yield return Section("Confirm mark", Row(save, saved, new ConfirmMark { Text = "Sent", IsComplete = true, Size = 28 }));

        var keywords = new KeywordChips { Keywords = ["portrait", "studio b", "black and white", "editorial"] };
        var added = 0;
        keywords.AddClicked += (_, _) => keywords.Add($"look {++added:00}");
        yield return Section("Keyword chips", keywords, new KeywordChips { Keywords = ["read only", "archive"], IsEditable = false });

        var running = new QueueRow { Code = "E-104", Title = "W-021 Studio B", Meta = "48 frames · JPG · 1.2 GB", Progress = .62, Status = Status.Pending, StatusText = "Exporting" };
        var failed = new QueueRow { Code = "E-103", Title = "W-024 On location", Meta = "112 frames · TIFF", Status = Status.Error };
        failed.RetryClicked += (_, _) => { failed.Status = Status.Pending; failed.StatusText = "Queued"; failed.Progress = null; };
        running.CancelClicked += (_, _) => _toasts.Show("Export cancelled");
        yield return Section("Queue row",
            new VerticalStackLayout
            {
                Children =
                {
                    running, failed,
                    new QueueRow { Code = "E-105", Title = "Campaign selects", Meta = "Preparing", Progress = null, StatusText = "Queued" },
                    new QueueRow { Code = "E-102", Title = "Portrait — Nov 18", Meta = "20 frames · JPG", Status = Status.Live },
                },
            });
    }

    // ------------------------------------------------------------------ media

    IEnumerable<View> MediaSections()
    {
        var length = TimeSpan.FromSeconds(222);
        var transport = new Transport();
        var transportCaption = Caption("Paused · repeat off");
        void Describe() => transportCaption.Text = $"{(transport.IsPlaying ? "Playing" : "Paused")} · shuffle {(transport.IsShuffle ? "on" : "off")} · repeat {transport.Repeat.ToString().ToLowerInvariant()}";
        transport.PlayPauseClicked += (_, _) => { transport.IsPlaying = !transport.IsPlaying; Describe(); };
        transport.ShuffleChanged += (_, _) => Describe();
        transport.RepeatChanged += (_, _) => Describe();
        yield return Section("Transport", transport, transportCaption, new Transport { Size = TransportSize.Medium, IsPlaying = true, Repeat = RepeatMode.One });

        var scrubber = new Scrubber { Duration = length, Position = TimeSpan.FromSeconds(96) };
        var seekCaption = Caption("1:36");
        scrubber.Seeking += (_, t) => seekCaption.Text = $"Seeking {DisplayParts.Time(t)}";
        scrubber.Seeked += (_, t) => seekCaption.Text = $"Seeked to {DisplayParts.Time(t)}";
        yield return Section("Scrubber", scrubber, seekCaption, new Scrubber { Duration = length, Position = TimeSpan.FromSeconds(40), IsCompact = true, ShowsRemaining = false });

        var volume = new VolumeRow { Volume = .64 };
        var output = new OutputSwitch { Outputs = ["Phone", "Speaker", "Studio"], SelectedIndex = 2, IsLinked = true };
        output.OutputChanged += (_, i) => output.IsLinked = i == 2;
        yield return Section("Volume row · output switch", volume, output);

        var eq = new EqBand { Frequencies = ["60", "250", "1K", "4K", "16K"], Gains = [3, 1.5, 0, -2, 4.5] };
        var eqCaption = Caption("Drag a band");
        eq.GainChanged += (_, e) => eqCaption.Text = $"{eq.Frequencies![e.Band]} · {e.Gain:+0.#;-0.#;0} dB";
        yield return Section("EQ band", eq, eqCaption);

        var eqRow = new DancingEq { IsPlaying = true };
        yield return Section("Dancing EQ", Row(eqRow, Caption("Playing"), new DancingEq(), Caption("Paused")));

        var scope = new Oscilloscope { HeightRequest = 56, IsPlaying = true, Volume = .64 };
        var scopePlay = new Chip { Text = "Playing", IsSelected = true, TogglesOnClick = true };
        scopePlay.Clicked += (_, _) => scope.IsPlaying = scopePlay.IsSelected;
        var boost = new Chip { Text = "Boost", TogglesOnClick = true };
        boost.Clicked += (_, _) => scope.IsBoosted = boost.IsSelected;
        yield return Section("Oscilloscope", new Panel { FillInk = Tokens.Key.Bg, Padding = Tokens.Space.S8, Content = scope }, Row(scopePlay, boost));

        var mini = new MiniPlayer { Title = "Midnight Tapes", Artist = "Orbit", Code = "T-101", Progress = .43 };
        mini.PlayPauseClicked += (_, _) => { mini.IsPlaying = !mini.IsPlaying; _nowPlaying.IsPlaying = mini.IsPlaying; };
        mini.NextClicked += (_, _) => _toasts.Show("Next track");
        mini.Expanded += (_, _) => _nowPlaying.IsOpen = true;
        _nowPlaying.Scrubber.Duration = length;
        _nowPlaying.Scrubber.Position = TimeSpan.FromSeconds(96);
        _nowPlaying.Output.Outputs = ["Phone", "Speaker", "Studio"];
        _nowPlaying.Transport.PlayPauseClicked += (_, _) => { _nowPlaying.IsPlaying = !_nowPlaying.IsPlaying; mini.IsPlaying = _nowPlaying.IsPlaying; };
        yield return Section("Mini player · now playing", mini, Caption("Press the mini player to open Now Playing"));

        var bar = new PlayerBar { Title = "Midnight Tapes", Artist = "Orbit", Code = "T-101", IsPlaying = true };
        bar.Scrubber.Duration = length;
        bar.Scrubber.Position = TimeSpan.FromSeconds(96);
        bar.Output.Outputs = ["Out", "Studio"];
        bar.Transport.PlayPauseClicked += (_, _) => bar.IsPlaying = !bar.IsPlaying;
        yield return Section("Player bar", bar, new PlayerBar { Title = "Low Light", Artist = "Orbit", Code = "T-102" },
            Caption("1280 and up: everything · 1024 to 1279: no scope · below 1024: volume and output fold"));

        var tracks = new System.Collections.ObjectModel.ObservableCollection<QueueTrack>(
            Enumerable.Range(1, 5000).Select(i => new QueueTrack($"Track {i:0000}", i % 3 == 0 ? "Orbit" : "Low Light", $"{2 + i % 4}:{i * 7 % 60:00}", $"T-{i:0000}")));
        var queue = new QueueList { ItemsSource = tracks, CurrentItem = tracks[2], IsPlaying = true, HeightRequest = 320 };
        queue.TrackClicked += (_, t) => queue.CurrentItem = t;
        queue.Reordered += (_, _) => _toasts.Show("Queue reordered");
        yield return Section("Queue list · 5,000 tracks", queue);
    }

    // ------------------------------------------------------------------ charts

    IEnumerable<View> ChartSections()
    {
        double[] week = [12, 18, 15, 22, 19, 27, 31, 26, 34, 38, 33, 41];
        yield return Section("Sparkline",
            new Grid
            {
                ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)],
                RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)],
                ColumnSpacing = Tokens.Space.S16,
                RowSpacing = Tokens.Space.S16,
                Children =
                {
                    new Sparkline { Values = week, Name = "Bookings" },
                    Column(1, new Sparkline { Values = [.. Enumerable.Range(0, 60).Select(i => 40 + 20 * Math.Sin(i / 6.0) + i % 7)], Kind = SparklineKind.Area, Name = "Visits" }),
                    Row1(new Sparkline { Values = week, Kind = SparklineKind.Bar, Name = "Uploads" }),
                    Row1(Column(1, new Sparkline { Values = [1, -1, 1, 1, -1, 1, -1, -1, 1, 1, 1, -1], Kind = SparklineKind.WinLoss, Name = "Deploys" })),
                },
            },
            new KpiTile { Label = "Bookings", Value = "41", Delta = "+24% vs Oct", Trend = Trend.Up, Chart = new Sparkline { Values = week, Name = "Bookings" } });

        yield return Section("Meter",
            new Meter { Label = "Storage", Value = 1.4, Maximum = 2, Warn = 1.6, Error = 1.9, ValueText = "1.4 / 2 TB" },
            new Meter { Label = "Upload quota", Value = 88, Maximum = 100, Warn = 80, Error = 95 },
            new Meter { Label = "Cache", Value = 97, Maximum = 100, Warn = 80, Error = 95 });

        yield return Section("Bullet chart",
            new BulletChart { Label = "Bookings", Value = 38, Target = 45, Bands = [20, 40, 60], BandNames = ["poor", "satisfactory", "good"] },
            new BulletChart { Label = "Response h", Value = 4.2, Target = 6, Bands = [4, 8, 12], BandNames = ["good", "satisfactory", "poor"], Format = "0.0" });

        yield return Section("Gauge chart",
            Row(
                new GaugeChart { Label = "CPU", Value = 42, Unit = "%", WidthRequest = 160 },
                new GaugeChart { Label = "Disk", Value = 86, Unit = "%", Warn = 80, Error = 95, WidthRequest = 160 }),
            new GaugeChart { Kind = GaugeKind.Linear, Label = "Render queue", Value = 64, Unit = "%" });

        var random = new Random(4);
        IList<IList<double>> Bins(double shift) => [[.. Enumerable.Range(0, 64).Select(i => Math.Exp(-Math.Pow((i - 28 - shift) / 11.0, 2)) * 100 + random.Next(0, 6))]];
        IList<IList<double>> Rgb() => [.. new[] { -6.0, 0, 8 }.Select(s => Bins(s)[0])];
        IList<IList<double>> Columns(int n) => [.. Enumerable.Range(0, n).Select(c => (IList<double>)[.. Enumerable.Range(0, 24).Select(_ => Math.Clamp(.45 + .3 * Math.Sin(c / 9.0) + random.NextDouble() * .25 - .12, 0, 1))])];
        IList<IList<double>> Vectors() => [.. Enumerable.Range(0, 600).Select(_ => (IList<double>)[random.NextDouble() * .3 - .2, random.NextDouble() * .3 - .05])];
        yield return Section("Scope box",
            new Grid
            {
                ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)],
                RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)],
                ColumnSpacing = Tokens.Space.S12,
                RowSpacing = Tokens.Space.S12,
                Children =
                {
                    new ScopeBox { Kind = ScopeKind.Histogram, Data = Rgb(), Summary = "Histogram, RGB, no clipping" },
                    Column(1, new ScopeBox { Kind = ScopeKind.Waveform, Data = Columns(120), Summary = "Waveform, mid-tones around 45 %" }),
                    Row1(new ScopeBox { Kind = ScopeKind.Vectorscope, Data = Vectors(), Summary = "Vectorscope, skin-tone line" }),
                    Row1(Column(1, new ScopeBox { Kind = ScopeKind.Parade, Data = Columns(120), Summary = "RGB parade, balanced" })),
                },
            },
            new ScopeBox { Kind = ScopeKind.Histogram, Data = Bins(0) });
    }

    static View Row1(View view)
    {
        Grid.SetRow(view, 1);
        return view;
    }

    static List<MediaItem> Photos(int count) =>
    [
        .. Enumerable.Range(1, count).Select(i => new MediaItem($"{i:0000}")
        {
            Rating = i * 7 % 6,
            Flag = i % 5 == 0 ? Flag.Reject : i % 3 == 0 ? Flag.Pick : Flag.None,
            Label = (ColorLabel)(i * 11 % 6),
        }),
    ];

    static List<NavItem> SidebarItems() =>
    [
        new("Today", "01"),
        new("CMS", "02", Count: 3),
        new("Social", "03", Count: 1) { IsAlert = true },
        new("Bookings", "04", Count: 2) { Children = [new("Calendar"), new("Requests", Count: 2), new("Packages")] },
        new("Clients", "05"),
        new("Mail", "06", Count: 4),
    ];

    static View Column(int column, View view)
    {
        Grid.SetColumn(view, column);
        return view;
    }
}
