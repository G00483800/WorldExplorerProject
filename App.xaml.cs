using WorldExplorer.Services;

namespace WorldExplorer;

public partial class App : Application
{
    private readonly LocalStorageService _storage;

    public App(LocalStorageService storage)
    {
        InitializeComponent();
        _storage = storage;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // Load saved theme right away so the app matches the user's preference on startup.
        _ = ApplySavedThemeAsync();
        return new Window(new AppShell());
    }

    private async Task ApplySavedThemeAsync()
    {
        var prefs = await _storage.LoadUserStateAsync();
        MainThread.BeginInvokeOnMainThread(() =>
        {
            UserAppTheme = prefs.IsDarkTheme ? AppTheme.Dark : AppTheme.Light;
        });
    }
}
