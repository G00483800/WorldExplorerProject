using WorldExplorer.Models;
using WorldExplorer.Services;

namespace WorldExplorer.Pages;
// Side-by-side comparison view for two countries (population, area, region, language, currency)
public partial class ComparePage : ContentPage
{
    private readonly CountryDataService _dataService;
    private readonly LocalStorageService _storage;

    private List<CountryRecord> _countries = [];
    private UserPreferencesData _prefs = new();

    public ComparePage(CountryDataService dataService, LocalStorageService storage)
    {
        InitializeComponent();
        _dataService = dataService;
        _storage = storage;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        // Reload preferences each time so Compact Numbers changes are respected
        _prefs = await _storage.LoadUserStateAsync();
        // Load and sort countries once, then populate both pickers with default selections
        if (_countries.Count == 0)
        {
            var (countries, _, _) = await _dataService.LoadCountriesAsync();
            _countries = countries.OrderBy(c => c.DisplayName).ToList();

            var names = _countries.Select(c => c.DisplayName).ToList();
            LeftCountryPicker.ItemsSource = names;
            RightCountryPicker.ItemsSource = names;

            if (_countries.Count >= 2)
            {
                LeftCountryPicker.SelectedIndex = 0;
                RightCountryPicker.SelectedIndex = 1;
            }
        }

        UpdateComparison();
    }
    // Recompute cards and deltas whenever either country picker changes
    private void OnSelectionChanged(object sender, EventArgs e) => UpdateComparison();
    // Populates both comparison cards and calculates population/area differences
    private void UpdateComparison()
    {
        if (LeftCountryPicker.SelectedIndex < 0 || RightCountryPicker.SelectedIndex < 0)
            return;

        var left = _countries[LeftCountryPicker.SelectedIndex];
        var right = _countries[RightCountryPicker.SelectedIndex];

        // Fill left card
        LeftFlagImage.Source = string.IsNullOrWhiteSpace(left.FlagUrl) ? null : left.FlagUrl;
        LeftNameLabel.Text = left.DisplayName;
        LeftCapitalLabel.Text = $"Capital: {left.CapitalDisplay}";
        LeftRegionLabel.Text = $"Region: {left.RegionDisplay}";
        LeftPopulationLabel.Text = $"Pop: {FormatNumber(left.Population, _prefs.UseCompactNumbers)}";
        LeftAreaLabel.Text = left.Area is > 0 ? $"Area: {FormatNumber(left.Area.Value, _prefs.UseCompactNumbers)} km²" : "Area: N/A";
        LeftLanguagesLabel.Text = $"Lang: {left.LanguagesDisplay}";
        LeftCurrenciesLabel.Text = $"Currency: {left.CurrenciesDisplay}";

        // Fill right card
        RightFlagImage.Source = string.IsNullOrWhiteSpace(right.FlagUrl) ? null : right.FlagUrl;
        RightNameLabel.Text = right.DisplayName;
        RightCapitalLabel.Text = $"Capital: {right.CapitalDisplay}";
        RightRegionLabel.Text = $"Region: {right.RegionDisplay}";
        RightPopulationLabel.Text = $"Pop: {FormatNumber(right.Population, _prefs.UseCompactNumbers)}";
        RightAreaLabel.Text = right.Area is > 0 ? $"Area: {FormatNumber(right.Area.Value, _prefs.UseCompactNumbers)} km²" : "Area: N/A";
        RightLanguagesLabel.Text = $"Lang: {right.LanguagesDisplay}";
        RightCurrenciesLabel.Text = $"Currency: {right.CurrenciesDisplay}";

        // Simple difference summary
        var popDiff = Math.Abs(left.Population - right.Population);
        var popWinner = left.Population >= right.Population ? left.DisplayName : right.DisplayName;
        PopulationDeltaLabel.Text = $"{popWinner} has {FormatNumber(popDiff, _prefs.UseCompactNumbers)} more people.";

        // Area difference summary (falls back when either country lacks area data)
        if (left.Area is > 0 && right.Area is > 0)
        {
            var areaDiff = Math.Abs(left.Area.Value - right.Area.Value);
            var areaWinner = left.Area.Value >= right.Area.Value ? left.DisplayName : right.DisplayName;
            AreaDeltaLabel.Text = $"{areaWinner} is larger by {FormatNumber(areaDiff, _prefs.UseCompactNumbers)} km².";
        }
        else
        {
            AreaDeltaLabel.Text = "Area comparison unavailable (missing data).";
        }
    }

    // Formats numeric metrics either with thousands separators or compact K/M/B suffixes
    private static string FormatNumber(double value, bool compact)
    {
        if (!compact) return $"{value:N0}";
        if (value >= 1_000_000_000) return $"{value / 1_000_000_000:0.##}B";
        if (value >= 1_000_000) return $"{value / 1_000_000:0.##}M";
        if (value >= 1_000) return $"{value / 1_000:0.#}K";
        return $"{value:N0}";
    }
}
