using StudioEli;
using Button = StudioEli.Button;
using OverlayPanel = StudioEli.Overlays.Panel;

namespace design_system.Gallery;

public partial class GalleryPage
{
    CancellationTokenSource? _overlayCts;

    /// <summary>Cancelled when the page unloads, so an awaited dialog does not outlive it.</summary>
    CancellationToken OverlayToken
    {
        get
        {
            if (_overlayCts is null)
            {
                _overlayCts = new CancellationTokenSource();
                Unloaded += (_, _) =>
                {
                    _overlayCts?.Cancel();
                    _overlayCts?.Dispose();
                    _overlayCts = null;
                };
            }
            return _overlayCts.Token;
        }
    }

    static readonly string[] Cities =
    [
        "Accra", "Amsterdam", "Athens", "Bangkok", "Barcelona", "Berlin", "Bogotá", "Brussels", "Buenos Aires", "Cairo",
        "Cape Town", "Copenhagen", "Dakar", "Delhi", "Dublin", "Helsinki", "Istanbul", "Jakarta", "Kyoto", "Lagos",
        "Lima", "Lisbon", "London", "Madrid", "Manila", "Marrakesh", "Melbourne", "Mexico City", "Montréal", "Mumbai",
        "Nairobi", "Oslo", "Paris", "Prague", "Reykjavík", "Rome", "Santiago", "São Paulo", "Seoul", "Stockholm",
        "Taipei", "Tokyo", "Toronto", "Vienna", "Warsaw", "Zürich",
    ];

    IEnumerable<View> OverlaySections()
    {
        // Popover
        var popoverTrigger = new Button { Text = "Details", Variant = ButtonVariant.Secondary };
        var popover = new Popover
        {
            Anchor = popoverTrigger,
            Content = new VerticalStackLayout
            {
                Padding = Tokens.Space.S14,
                Spacing = Tokens.Space.S6,
                MaximumWidthRequest = 260,
                Children =
                {
                    new TextBlock(Tokens.Text.Eyebrow, Tokens.Key.InkMuted, "Session"),
                    new TextBlock(Tokens.Text.Body, Tokens.Key.Ink, "Night run, 44 tracks").Wrapping(),
                    new TextBlock(Tokens.Text.Meta, Tokens.Key.InkFaint, "2 h 51 min · 1.2 GB"),
                },
            },
        };
        popoverTrigger.Clicked += (_, _) => popover.IsOpen = !popover.IsOpen;
        yield return Section("Popover", Row(popoverTrigger));

        // Dropdown and Combobox
        yield return Section("Dropdown",
            Narrow(new Dropdown { Label = "City", Placeholder = "Choose a city", Items = Cities, MinWidth = 240 }, 320),
            Narrow(new Dropdown { Label = "Sort", Items = ["Newest", "Oldest", "Title", "Artist"], SelectedIndex = 0, Density = Density.Compact }, 240),
            Narrow(new Dropdown { Label = "Region", Placeholder = "Unavailable", Items = Cities, IsEnabled = false }, 320));

        yield return Section("Combobox",
            Narrow(new Combobox { Label = "Destination", Placeholder = "Type a city", Items = Cities }, 320));

        // Menu
        var menuTrigger = new Button { Text = "Actions", Variant = ButtonVariant.Secondary, Icon = IconKind.More };
        var menu = new Menu
        {
            Items =
            [
                new MenuAction("Rename") { Shortcut = "⌘R", Invoked = () => _toasts.Show("Renamed") },
                new MenuAction("Duplicate") { Shortcut = "⌘D", Invoked = () => _toasts.Show("Duplicated") },
                new MenuAction("Move to archive") { IsEnabled = false },
                MenuAction.Separator(),
                new MenuAction("Delete") { Shortcut = "⌫", IsDestructive = true, Invoked = () => _toasts.Show("Deleted", ToastKind.Info, "Undo", () => { }) },
            ],
        };
        menuTrigger.Clicked += (_, _) => menu.Open(menuTrigger);

        var numberedTrigger = new Button { Text = "Track", Variant = ButtonVariant.Ghost };
        var numbered = new Menu
        {
            HeaderTitle = "Undertow",
            HeaderMeta = "Side B · 4:12",
            HeaderCode = "T-103",
            IsNumbered = true,
            Items =
            [
                new MenuAction("Play next") { Invoked = () => _toasts.Show("Playing next") },
                new MenuAction("Add to queue") { Invoked = () => _toasts.Show("Queued") },
                new MenuAction("Go to album"),
                new MenuAction("Remove") { IsDestructive = true, Invoked = () => _toasts.Show("Removed") },
            ],
        };
        numberedTrigger.Clicked += (_, _) => numbered.Open(numberedTrigger);
        yield return Section("Menu", Row(menuTrigger, numberedTrigger));

        // ContextMenu
        var target = new Panel
        {
            StrokeInk = Tokens.Key.Rule,
            HeightRequest = 96,
            WidthRequest = 280,
            HorizontalOptions = LayoutOptions.Start,
            Content = new TextBlock(Tokens.Text.Label, Tokens.Key.InkMuted, "Right-click or long-press") { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center },
        };
        ContextMenu.SetMenu(target, new Menu
        {
            Items =
            [
                new MenuAction("Copy") { Shortcut = "⌘C", Invoked = () => _toasts.Show("Copied") },
                new MenuAction("Share") { Invoked = () => _toasts.Show("Shared") },
                MenuAction.Separator(),
                new MenuAction("Delete") { IsDestructive = true, Invoked = () => _toasts.Show("Deleted") },
            ],
        });
        yield return Section("Context menu", target);

        // Menubar
        yield return Section("Menubar", new Menubar
        {
            Menus =
            [
                new MenubarMenu("File", [new MenuAction("New") { Shortcut = "⌘N" }, new MenuAction("Open") { Shortcut = "⌘O" }, MenuAction.Separator(), new MenuAction("Close") { Shortcut = "⌘W" }]),
                new MenubarMenu("Edit", [new MenuAction("Undo") { Shortcut = "⌘Z" }, new MenuAction("Redo") { Shortcut = "⇧⌘Z" }, MenuAction.Separator(), new MenuAction("Select all") { Shortcut = "⌘A" }]),
                new MenubarMenu("View", [new MenuAction("Zoom in") { Shortcut = "⌘+" }, new MenuAction("Zoom out") { Shortcut = "⌘-" }]),
                new MenubarMenu("Help", [new MenuAction("Shortcuts") { Shortcut = "⌘/" }]),
            ],
        });

        // Tooltip and KeyHint
        var export = new Button { Text = "Export", Variant = ButtonVariant.Secondary };
        Tooltip.SetText(export, "Export the session");
        Tooltip.SetShortcut(export, "⌘E");
        var share = new Button { Text = "Share", Variant = ButtonVariant.Ghost };
        Tooltip.SetText(share, "Copy a link");
        yield return Section("Tooltip and KeyHint",
            Row(export, share),
            Row(new KeyHint("⌘K"), new KeyHint("⇧⌘P"), new KeyHint("Esc"), new KeyHint("Ctrl+Enter")));

        // Dialog
        var name = new Field { Label = "Name", Text = "Night run" };
        var notes = new Field { Label = "Notes", Placeholder = "Optional" };
        var save = new Button { Text = "Save", Variant = ButtonVariant.Primary };
        var cancel = new Button { Text = "Cancel", Variant = ButtonVariant.Secondary };
        var dialog = new Dialog
        {
            Title = "Rename session",
            Meta = "44 tracks · 2 h 51 min",
            Child = new VerticalStackLayout { Spacing = Tokens.Space.S16, Children = { name, notes } },
            Actions = [cancel, save],
        };
        save.Clicked += (_, _) => dialog.Close(name.Text);
        cancel.Clicked += (_, _) => dialog.Close();
        var dialogTrigger = new Button { Text = "Rename", Variant = ButtonVariant.Secondary };
        dialogTrigger.Clicked += async (_, _) =>
        {
            var result = await dialog.ShowAsync<string>(dialogTrigger, OverlayToken);
            if (result is not null) _toasts.Show($"Saved as {result}");
        };

        // AlertDialog
        var alert = new AlertDialog
        {
            Title = "Delete 3 photos?",
            Meta = "3 photos · 12.4 MB",
            ConfirmText = "Delete",
            IsDestructive = true,
        };
        var alertTrigger = new Button { Text = "Delete", Variant = ButtonVariant.Danger };
        alertTrigger.Clicked += async (_, _) =>
        {
            var confirmed = await alert.ConfirmAsync(alertTrigger, OverlayToken);
            _toasts.Show(confirmed ? "3 photos deleted" : "Kept", ToastKind.Info);
        };

        // Overlay Panel
        var panelClose = new Button { Text = "Done", Variant = ButtonVariant.Primary };
        var panel = new OverlayPanel
        {
            Title = "Storage",
            Meta = "61 % used",
            Child = new StatGridDemo(),
            Actions = [panelClose],
        };
        panelClose.Clicked += (_, _) => panel.Close();
        var panelTrigger = new Button { Text = "Storage", Variant = ButtonVariant.Ghost };
        panelTrigger.Clicked += async (_, _) => await panel.ShowAsync(panelTrigger, OverlayToken);
        yield return Section("Dialog, alert and panel", Row(dialogTrigger, alertTrigger, panelTrigger));

        // HoverCard
        yield return Section("Hover card", new HoverCard
        {
            Child = new TextBlock(Tokens.Text.Body, Tokens.Key.AccentText, "Mira Okafor") { Padding = new Thickness(0, Tokens.Space.S4) },
            Card = new VerticalStackLayout
            {
                Spacing = Tokens.Space.S6,
                Children =
                {
                    new TextBlock(Tokens.Text.Body, Tokens.Key.Ink, "Mira Okafor"),
                    new TextBlock(Tokens.Text.Meta, Tokens.Key.InkMuted, "Producer · 128 tracks"),
                    new TextBlock(Tokens.Text.Meta, Tokens.Key.InkFaint, "Joined 2023"),
                },
            },
        });

        // CommandPalette
        var palette = new CommandPalette
        {
            Commands =
            [
                new CommandItem("Go to library", () => _toasts.Show("Library")) { Group = "Navigate", Shortcut = "G L" },
                new CommandItem("Go to queue", () => _toasts.Show("Queue")) { Group = "Navigate", Shortcut = "G Q" },
                new CommandItem("Go to settings", () => _toasts.Show("Settings")) { Group = "Navigate", Shortcut = "⌘," },
                new CommandItem("New playlist", () => _toasts.Show("Playlist created")) { Group = "Create", Shortcut = "⌘N" },
                new CommandItem("Import files", () => _toasts.Show("Import started")) { Group = "Create", Keywords = "upload add" },
                new CommandItem("Switch theme", () => _toasts.Show("Theme")) { Group = "View", Keywords = "dark light extremo" },
                new CommandItem("Toggle density", () => _toasts.Show("Density")) { Group = "View" },
            ],
        };
        var paletteTrigger = new Button { Text = "Commands", Variant = ButtonVariant.Secondary, Icon = IconKind.Search };
        Tooltip.SetText(paletteTrigger, "Command palette");
        Tooltip.SetShortcut(paletteTrigger, "⌘K");
        paletteTrigger.Clicked += async (_, _) => await palette.ShowAsync(paletteTrigger, OverlayToken);
        yield return Section("Command palette", Row(paletteTrigger));

        // ButtonGroup and SplitButton
        var split = new SplitButton
        {
            Text = "Publish",
            Variant = ButtonVariant.Primary,
            Items =
            [
                new MenuAction("Publish privately") { Invoked = () => _toasts.Show("Published privately") },
                new MenuAction("Schedule") { Invoked = () => _toasts.Show("Scheduled") },
            ],
        };
        split.Clicked += (_, _) => _toasts.Show("Published");
        yield return Section("Button group",
            new ButtonGroup { Buttons = [new Button { Text = "Cut" }, new Button { Text = "Copy" }, new Button { Text = "Paste" }] },
            new ButtonGroup { Orientation = StackOrientation.Vertical, WidthRequest = 160, Buttons = [new Button { Text = "Top" }, new Button { Text = "Middle" }, new Button { Text = "Bottom" }] },
            split);
    }

    /// <summary>A small two-by-two figure grid for the overlay panel demo.</summary>
    sealed class StatGridDemo : Grid
    {
        public StatGridDemo()
        {
            ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)];
            RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)];
            ColumnSpacing = Tokens.Space.S16;
            RowSpacing = Tokens.Space.S16;
            (string Label, string Value)[] stats = [("Audio", "38 GB"), ("Photos", "12 GB"), ("Cache", "2.1 GB"), ("Free", "31 GB")];
            for (var i = 0; i < stats.Length; i++)
            {
                this.Add(new VerticalStackLayout
                {
                    Spacing = Tokens.Space.S4,
                    Children =
                    {
                        new TextBlock(Tokens.Text.Eyebrow, Tokens.Key.InkMuted, stats[i].Label),
                        new TextBlock(Tokens.Text.Value, Tokens.Key.Ink, stats[i].Value),
                    },
                }, i % 2, i / 2);
            }
        }
    }
}
