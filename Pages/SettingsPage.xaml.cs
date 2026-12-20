using WorldExplorer.Models;
using WorldExplorer.Services;

namespace WorldExplorer.Pages;

public partial class SettingsPage : ContentPage
{
    private readonly LocalStorageService _storage;
    private UserPreferencesData _prefs = new();
    private bool _isLoading;

    public SettingsPage(LocalStorageService storage)
    {
        InitializeComponent();
        _storage = storage;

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

        _prefs = await _storage.LoadUserStateAsync();
        DarkThemeSwitch.IsToggled = _prefs.IsDarkTheme;
        CompactNumbersSwitch.IsToggled = _prefs.UseCompactNumbers;
        DefaultRegionPicker.SelectedItem = _prefs.DefaultRegion;
        DefaultSortPicker.SelectedItem = _prefs.DefaultSort;
        QuestionCountPicker.SelectedItem = _prefs.QuizQuestionCount;

        if (!string.IsNullOrWhiteSpace(_prefs.CustomAvatarPath) && File.Exists(_prefs.CustomAvatarPath))
            AvatarImage.Source = ImageSource.FromFile(_prefs.CustomAvatarPath);

        _isLoading = false;
    }

    private async void OnPickAvatarClicked(object sender, EventArgs e)
    {
        var savedPath = await _storage.ImportCustomAvatarAsync();
        if (string.IsNullOrWhiteSpace(savedPath))
            return;

        _prefs.CustomAvatarPath = savedPath;
        AvatarImage.Source = ImageSource.FromFile(savedPath);
        await _storage.SaveUserStateAsync(_prefs);
        SaveStatusLabel.Text = "Custom image saved.";
    }

    private void OnSettingChanged(object sender, EventArgs e)
    {
        if (_isLoading)
            return;

        if (Application.Current is not null)
        {
            Application.Current.UserAppTheme = DarkThemeSwitch.IsToggled ? AppTheme.Dark : AppTheme.Light;
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        _prefs.IsDarkTheme = DarkThemeSwitch.IsToggled;
        _prefs.UseCompactNumbers = CompactNumbersSwitch.IsToggled;
        _prefs.DefaultRegion = DefaultRegionPicker.SelectedItem as string ?? "All";
        _prefs.DefaultSort = DefaultSortPicker.SelectedItem as string ?? "Name";
        _prefs.QuizQuestionCount = QuestionCountPicker.SelectedItem is int count ? count : 10;

        await _storage.SaveUserStateAsync(_prefs);
        SaveStatusLabel.Text = "Settings saved.";
    }
}
