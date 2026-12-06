namespace StudioEli;

public static class Hosting
{
    /// <summary>Registers the IBM Plex fonts and the handler changes the controls need.</summary>
    public static MauiAppBuilder UseStudioEli(this MauiAppBuilder builder)
    {
        builder.ConfigureFonts(Fonts.Register);
        BareEntry.Configure();
        return builder;
    }
}
