using Microsoft.Extensions.Logging;
using StudioEli;

namespace design_system;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseStudioEli();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
