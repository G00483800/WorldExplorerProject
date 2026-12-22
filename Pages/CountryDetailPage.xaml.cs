using WorldExplorer.Models;
using WorldExplorer.Services;

namespace WorldExplorer.Pages;

// Receives the selected CountryRecord passed via Shell navigation parameters
[QueryProperty(nameof(Country), "Country")]
public partial class CountryDetailPage : ContentPage
{
    private readonly LocalStorageService _storage;
    private CountryRecord? _country;
    private UserPreferencesData _prefs = new();

    // Setting this property triggers UI binding whenever a country is passed in
    public CountryDetailPage(LocalStorageService storage)
    {
        InitializeComponent();
        _storage = storage;
    }

    public CountryRecord? Country
    {
        get => _country;
        set
        {
            _country = value;
            _ = BindCountryAsync();
        }
    }

    // Loads user preferences and populates all UI labels and the flag image
    private async Task BindCountryAsync()
    {
        if (_country is null)
            return;
        // Fetch latest preferences (needed for compact number formatting and favourites)
        _prefs = await _storage.LoadUserStateAsync();
        // Set page title, country name, and flag image (if URL is present)
        Title = _country.DisplayName;
        NameLabel.Text = _country.DisplayName;
        FlagImage.Source = string.IsNullOrWhiteSpace(_country.FlagUrl) ? null : _country.FlagUrl;
        // Display location details with a fallback when subregion is missing
        CapitalLabel.Text = _country.CapitalDisplay;
        RegionLabel.Text = _country.RegionDisplay;
        SubregionLabel.Text = string.IsNullOrWhiteSpace(_country.Subregion) ? "N/A" : _country.Subregion;
        // Format population and area according to the user's Compact Numbers setting
        PopulationLabel.Text = FormatNumber(_country.Population, _prefs.UseCompactNumbers);
        AreaLabel.Text = _country.Area is > 0
            ? $"{FormatNumber(_country.Area.Value, _prefs.UseCompactNumbers)} km²"
            : "N/A";

        LanguagesLabel.Text = _country.LanguagesDisplay;
        CurrenciesLabel.Text = _country.CurrenciesDisplay;
        // Show latitude/longitude rounded to 2 decimal places when available
        CoordinatesLabel.Text = _country.LatLng is { Count: >= 2 }
            ? $"{_country.LatLng[0]:0.00}, {_country.LatLng[1]:0.00}"
            : "N/A";
        // Join bordering country codes into a comma-separated list
        BordersLabel.Text = _country.Borders is { Count: > 0 }
            ? string.Join(", ", _country.Borders)
            : "No land borders listed";

        UpdateFavouriteButtonText();
    }
    // Updates the button label based on whether this country is saved as a favourite
    private void UpdateFavouriteButtonText()
    {
        if (_country is null)
            return;

        var isFav = _prefs.FavouriteCodes.Contains(_country.Code);
        FavouriteButton.Text = isFav ? "Remove from Favourites" : "Add to Favourites";
    }
    // Adds or removes the current country from favourites and persists the change
    private async void OnToggleFavouriteClicked(object sender, EventArgs e)
    {
        if (_country is null)
            return;

        if (_prefs.FavouriteCodes.Contains(_country.Code))
            _prefs.FavouriteCodes.Remove(_country.Code);
        else
            _prefs.FavouriteCodes.Add(_country.Code);

        await _storage.SaveUserStateAsync(_prefs);
        UpdateFavouriteButtonText();
    }

    // Shared formatting helper so the Compact Numbers setting visibly updates the UI.
    private static string FormatNumber(double value, bool compact)
    {
        if (!compact) return $"{value:N0}";
        if (value >= 1_000_000_000) return $"{value / 1_000_000_000:0.##}B";
        if (value >= 1_000_000) return $"{value / 1_000_000:0.##}M";
        if (value >= 1_000) return $"{value / 1_000:0.#}K";
        return $"{value:N0}";
    }
}
