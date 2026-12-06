using StudioEli;

namespace design_system;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        Theme.Apply(Theme.ForAppTheme(ThemeId.Paper, RequestedTheme));
    }

    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new Gallery.GalleryPage()) { Title = "STUDIO ELI" };
}
