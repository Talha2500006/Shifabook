using Microsoft.Extensions.Logging;
using ShifaBook.Mobile.Services;
using ShifaBook.Shared.UI.Services;

namespace ShifaBook.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Services.AddMauiBlazorWebView();

#if ANDROID
        var defaultApiUrl = "http://10.0.2.2:5113";
#else
        var defaultApiUrl = "http://localhost:5113";
#endif

        builder.Services.AddSingleton<ITokenStore, MauiTokenStore>();
        builder.Services.AddSingleton<ILocalStore, SqliteLocalStore>();
        builder.Services.AddShifaBookSharedUi(defaultApiUrl);

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
