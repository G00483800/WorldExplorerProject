// MauiProgram.cs
using WorldExplorer.Pages;
using WorldExplorer.Services;

namespace WorldExplorer;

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
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Register shared services as singletons so every page uses the same data and settings.
        builder.Services.AddSingleton<HttpClient>();
        builder.Services.AddSingleton<LocalStorageService>();
        builder.Services.AddSingleton<CountryDataService>();
        builder.Services.AddSingleton<QuizEngine>();

        // Register pages so Shell navigation can inject services automatically.
        builder.Services.AddTransient<CountriesPage>();
        builder.Services.AddTransient<CountryDetailPage>();
        builder.Services.AddTransient<ComparePage>();
        builder.Services.AddTransient<ChallengePage>();
        builder.Services.AddTransient<SettingsPage>();

        return builder.Build();
    }
}