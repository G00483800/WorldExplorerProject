// Services/CountryDataService.cs
using System.Text.Json;
using WorldExplorer.Models;

namespace WorldExplorer.Services;

// Downloads countries once, caches locally, and falls back to cache when offline.
public sealed class CountryDataService(HttpClient httpClient, LocalStorageService storage)
{
    private const string DatasetUrl =
        "https://raw.githubusercontent.com/DonH-ITS/jsonfiles/main/countries-2026.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<(List<CountryRecord> Countries, string StatusMessage, bool FromCache)> LoadCountriesAsync(
        bool forceRefresh = false)
    {
        // Use cached data first unless the user explicitly asks to refresh.
        var cached = await storage.LoadCountriesCacheAsync();
        if (!forceRefresh && cached.Count > 0)
            return (cached, $"Loaded {cached.Count} countries from local cache.", true);

        try
        {
            using var response = await httpClient.GetAsync(DatasetUrl);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync();
            var downloaded = await JsonSerializer.DeserializeAsync<List<CountryRecord>>(stream, SerializerOptions)
                             ?? [];

            if (downloaded.Count > 0)
            {
                await storage.SaveCountriesCacheAsync(downloaded);
                return (downloaded, $"Synced {downloaded.Count} countries online.", false);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            // If offline or the server fails, keep the app usable with old cached data.
            if (cached.Count > 0)
                return (cached, "Offline or unreachable — showing cached countries.", true);

            return ([], $"Unable to load country data: {ex.Message}", true);
        }

        return (cached, "No country records returned.", true);
    }
}