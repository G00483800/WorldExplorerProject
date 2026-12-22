// Pages/CountriesPage.xaml.cs
using WorldExplorer.Models;
using WorldExplorer.Services;

namespace WorldExplorer.Pages;
// Displays a searchable, filterable, and sortable list of countries with favourite support
public partial class CountriesPage : ContentPage
{
    private readonly CountryDataService _dataService;
    private readonly LocalStorageService _storage;

    private List<CountryRecord> _allCountries = [];
    private UserPreferencesData _prefs = new();
    private bool _isLoaded; // Tracks whether initial dataset load has completed
    private bool _isBusyLoad; // Guard against overlapping refresh/load calls
    private bool _isSettingUpPickers; // Prevents premature filter runs while setting picker items.

    public CountriesPage(CountryDataService dataService, LocalStorageService storage)
    {
        InitializeComponent();
        _dataService = dataService;
        _storage = storage;
        // Populate sort options once during construction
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
                // Re-apply filters in case preferences or favourites changed
                ApplyFiltersAndSort();
            }
        }
        catch (Exception ex)
        {
            SetBusy(false, $"Failed to load state: {ex.Message}");
        }
    }
    // Updates IsFavourite on each loaded record using case-insensitive code matching
    private void SyncFavouriteFlags()
    {
        var favSet = _prefs.FavouriteCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var country in _allCountries)
            country.IsFavourite = favSet.Contains(country.Code);
    }
    // Loads country data from cache/API, rebuilds region filter options, and applies defaults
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

            // Apply saved region and sort defaults without triggering intermediate filter passes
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

    // Filters by search query, region, and favourites toggle, then sorts the result
    private void ApplyFiltersAndSort()
    {
        if (_isSettingUpPickers)
            return;

        IEnumerable<CountryRecord> query = _allCountries;

        // Filter by country display name
        var search = SearchInput.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.DisplayName.Contains(search, StringComparison.OrdinalIgnoreCase));

        // Filter by selected region unless "All" is chosen
        var selectedRegion = RegionPicker.SelectedItem as string;
        if (!string.IsNullOrWhiteSpace(selectedRegion) && selectedRegion != "All")
            query = query.Where(c => string.Equals(c.RegionDisplay, selectedRegion, StringComparison.OrdinalIgnoreCase));
        // Optionally restrict list to favourited countries
        if (FavouritesSwitch.IsToggled)
            query = query.Where(c => c.IsFavourite);

        // Sort according to active picker selection
        var sortOption = SortPicker.SelectedItem as string ?? "Name";
        query = sortOption switch
        {
            "Population (High-Low)" => query.OrderByDescending(c => c.Population),
            "Area (Largest)" => query.OrderByDescending(c => c.Area ?? 0),
            _ => query.OrderBy(c => c.DisplayName)
        };

        CountriesView.ItemsSource = query.ToList();
    }

    // Synchronizes loading indicators, status text, and pull-to-refresh state
    private void SetBusy(bool isBusy, string message)
    {
        BusyIndicator.IsVisible = isBusy;
        BusyIndicator.IsRunning = isBusy;
        StatusLabel.Text = message;
        CountriesRefreshView.IsRefreshing = false;
    }

    // UI event handlers for live filtering and manual/pull-to-refresh reloads
    private void OnSearchTextChanged(object sender, TextChangedEventArgs e) => ApplyFiltersAndSort();
    private void OnFilterChanged(object sender, EventArgs e) => ApplyFiltersAndSort();
    private void OnFavouritesToggled(object sender, ToggledEventArgs e) => ApplyFiltersAndSort();

    private async void OnRefreshClicked(object sender, EventArgs e) => await LoadDataAsync(forceRefresh: true);
    private async void OnRefreshing(object sender, EventArgs e) => await LoadDataAsync(forceRefresh: true);

    // Navigates to CountryDetailPage with the tapped CountryRecord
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

    // Toggles a country's favourite status, saves preferences, and updates filtered view if needed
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
        // Refresh list immediately if the user is viewing only favourites
        if (FavouritesSwitch.IsToggled)
            ApplyFiltersAndSort();
    }
}
