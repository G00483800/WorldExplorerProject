// Pages/CountriesPage.xaml.cs
using WorldExplorer.Models;
using WorldExplorer.Services;

namespace WorldExplorer.Pages;

public partial class CountriesPage : ContentPage
{
    private readonly CountryDataService _dataService;
    private readonly LocalStorageService _storage;

    private List<CountryRecord> _allCountries = [];
    private UserPreferencesData _prefs = new();
    private bool _isLoaded;
    private bool _isBusyLoad;
    private bool _isSettingUpPickers; // Prevents premature filter runs while setting picker items.

    public CountriesPage(CountryDataService dataService, LocalStorageService storage)
    {
        InitializeComponent();
        _dataService = dataService;
        _storage = storage;

        _isSettingUpPickers = true;
        SortPicker.ItemsSource = new List<string> { "Name", "Population (High-Low)", "Area (Largest)" };
        _isSettingUpPickers = false;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            // Reload saved favourites/preferences whenever returning from Detail or Settings.
            _prefs = await _storage.LoadUserStateAsync();
            SyncFavouriteFlags();

            if (!_isLoaded)
            {
                await LoadDataAsync(forceRefresh: false);
                _isLoaded = true;
            }
            else
            {
                ApplyFiltersAndSort();
            }
        }
        catch (Exception ex)
        {
            SetBusy(false, $"Failed to load state: {ex.Message}");
        }
    }

    private void SyncFavouriteFlags()
    {
        var favSet = _prefs.FavouriteCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var country in _allCountries)
            country.IsFavourite = favSet.Contains(country.Code);
    }

    private async Task LoadDataAsync(bool forceRefresh)
    {
        if (_isBusyLoad)
            return;

        _isBusyLoad = true;
        SetBusy(true, forceRefresh ? "Downloading latest countries..." : "Loading countries...");

        try
        {
            var (countries, status, _) = await _dataService.LoadCountriesAsync(forceRefresh);
            _allCountries = countries;
            SyncFavouriteFlags();

            // Build region options dynamically from the dataset so it never drifts from JSON.
            var regions = _allCountries
                .Select(c => c.RegionDisplay)
                .Distinct()
                .OrderBy(r => r)
                .ToList();
            regions.Insert(0, "All");

            _isSettingUpPickers = true;
            RegionPicker.ItemsSource = regions;
            RegionPicker.SelectedItem = regions.Contains(_prefs.DefaultRegion) ? _prefs.DefaultRegion : "All";
            SortPicker.SelectedItem = _prefs.DefaultSort switch
            {
                "Population" => "Population (High-Low)",
                "Area" => "Area (Largest)",
                _ => "Name"
            };
            _isSettingUpPickers = false;

            ApplyFiltersAndSort();
            SetBusy(false, status);
        }
        catch (Exception ex)
        {
            _isSettingUpPickers = false;
            SetBusy(false, $"Error loading countries: {ex.Message}");
        }
        finally
        {
            _isBusyLoad = false;
        }
    }

    private void ApplyFiltersAndSort()
    {
        if (_isSettingUpPickers)
            return;

        IEnumerable<CountryRecord> query = _allCountries;

        var search = SearchInput.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.DisplayName.Contains(search, StringComparison.OrdinalIgnoreCase));

        var selectedRegion = RegionPicker.SelectedItem as string;
        if (!string.IsNullOrWhiteSpace(selectedRegion) && selectedRegion != "All")
            query = query.Where(c => string.Equals(c.RegionDisplay, selectedRegion, StringComparison.OrdinalIgnoreCase));

        if (FavouritesSwitch.IsToggled)
            query = query.Where(c => c.IsFavourite);

        var sortOption = SortPicker.SelectedItem as string ?? "Name";
        query = sortOption switch
        {
            "Population (High-Low)" => query.OrderByDescending(c => c.Population),
            "Area (Largest)" => query.OrderByDescending(c => c.Area ?? 0),
            _ => query.OrderBy(c => c.DisplayName)
        };

        CountriesView.ItemsSource = query.ToList();
    }

    private void SetBusy(bool isBusy, string message)
    {
        BusyIndicator.IsVisible = isBusy;
        BusyIndicator.IsRunning = isBusy;
        StatusLabel.Text = message;
        CountriesRefreshView.IsRefreshing = false;
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e) => ApplyFiltersAndSort();
    private void OnFilterChanged(object sender, EventArgs e) => ApplyFiltersAndSort();
    private void OnFavouritesToggled(object sender, ToggledEventArgs e) => ApplyFiltersAndSort();

    private async void OnRefreshClicked(object sender, EventArgs e) => await LoadDataAsync(forceRefresh: true);
    private async void OnRefreshing(object sender, EventArgs e) => await LoadDataAsync(forceRefresh: true);

    private async void OnCountrySelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not CountryRecord selected)
            return;

        // Clear selection so tapping the same row again after returning still fires SelectionChanged.
        CountriesView.SelectedItem = null;

        await Shell.Current.GoToAsync(nameof(CountryDetailPage), new Dictionary<string, object>
        {
            ["Country"] = selected
        });
    }

    private async void OnFavouriteClicked(object sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: CountryRecord country })
            return;

        if (_prefs.FavouriteCodes.Contains(country.Code))
        {
            _prefs.FavouriteCodes.Remove(country.Code);
            country.IsFavourite = false;
        }
        else
        {
            _prefs.FavouriteCodes.Add(country.Code);
            country.IsFavourite = true;
        }

        await _storage.SaveUserStateAsync(_prefs);

        if (FavouritesSwitch.IsToggled)
            ApplyFiltersAndSort();
    }
}
