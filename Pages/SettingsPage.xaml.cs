using WorldExplorer.Models;
using WorldExplorer.Services;

namespace WorldExplorer.Pages;

public partial class SettingsPage : ContentPage
{
    private readonly LocalStorageService _storage;
    private UserPreferencesData _prefs = new();
    private bool _isLoading; // Prevents change events from firing while loading saved values

    public SettingsPage(LocalStorageService storage)
    {
        InitializeComponent();
        _storage = storage;
        // Populate picker dropdown options
        DefaultRegionPicker.ItemsSource = new List<string>
        {
            "All", "Africa", "Americas", "Antarctic", "Asia", "Europe", "Oceania"
        };

        DefaultSortPicker.ItemsSource = new List<string>
        {
            "Name", "Population", "Area"
        };

        QuestionCountPicker.ItemsSource = new List<int> { 5, 10, 15, 20 };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _isLoading = true;
        // Load saved preferences from local storage and apply them to UI controls
        _prefs = await _storage.LoadUserStateAsync();
        DarkThemeSwitch.IsToggled = _prefs.IsDarkTheme;
        CompactNumbersSwitch.IsToggled = _prefs.UseCompactNumbers;
        DefaultRegionPicker.SelectedItem = _prefs.DefaultRegion;
        DefaultSortPicker.SelectedItem = _prefs.DefaultSort;
        QuestionCountPicker.SelectedItem = _prefs.QuizQuestionCount;
        // Restore custom avatar if the file still exists on disk
        if (!string.IsNullOrWhiteSpace(_prefs.CustomAvatarPath) && File.Exists(_prefs.CustomAvatarPath))
            AvatarImage.Source = ImageSource.FromFile(_prefs.CustomAvatarPath);

        _isLoading = false;
    }

    private async void OnPickAvatarClicked(object sender, EventArgs e)
    {
        // Let the user pick and copy an avatar image into app storage
        var savedPath = await _storage.ImportCustomAvatarAsync();
        if (string.IsNullOrWhiteSpace(savedPath))
            return;
        // Update UI and immediately persist the new avatar path
        _prefs.CustomAvatarPath = savedPath;
        AvatarImage.Source = ImageSource.FromFile(savedPath);
        await _storage.SaveUserStateAsync(_prefs);
        SaveStatusLabel.Text = "Custom image saved.";
    }

    private void OnSettingChanged(object sender, EventArgs e)
    {
        // Ignore events triggered during initial page load
        if (_isLoading)
            return;
        // Apply light/dark theme immediately when toggled
        if (Application.Current is not null)
        {
            Application.Current.UserAppTheme = DarkThemeSwitch.IsToggled ? AppTheme.Dark : AppTheme.Light;
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        // Read current values from UI controls with safe fallbacks
        _prefs.IsDarkTheme = DarkThemeSwitch.IsToggled;
        _prefs.UseCompactNumbers = CompactNumbersSwitch.IsToggled;
        _prefs.DefaultRegion = DefaultRegionPicker.SelectedItem as string ?? "All";
        _prefs.DefaultSort = DefaultSortPicker.SelectedItem as string ?? "Name";
        _prefs.QuizQuestionCount = QuestionCountPicker.SelectedItem is int count ? count : 10;
        // Persist updated preferences and notify the user
        await _storage.SaveUserStateAsync(_prefs);
        SaveStatusLabel.Text = "Settings saved.";
    }
}
