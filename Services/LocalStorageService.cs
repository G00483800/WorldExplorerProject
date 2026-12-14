// Services/LocalStorageService.cs
using System.Text.Json;
using WorldExplorer.Models;

namespace WorldExplorer.Services;

// Handles reading and writing JSON files inside MAUI's private app data folder.
public sealed class LocalStorageService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _cachePath = Path.Combine(FileSystem.AppDataDirectory, "countries_cache.json");
    private readonly string _statePath = Path.Combine(FileSystem.AppDataDirectory, "user_state.json");

    // Saves a local copy of countries so normal browsing doesn't re-download the whole file.
    public async Task SaveCountriesCacheAsync(IReadOnlyList<CountryRecord> countries)
    {
        try
        {
            var json = JsonSerializer.Serialize(countries, JsonOptions);
            await File.WriteAllTextAsync(_cachePath, json);
        }
        catch
        {
            // Ignore write errors so the UI keeps running.
        }
    }

    // Returns an empty list on first run or if the cache file is damaged.
    public async Task<List<CountryRecord>> LoadCountriesCacheAsync()
    {
        if (!File.Exists(_cachePath))
            return [];

        try
        {
            var json = await File.ReadAllTextAsync(_cachePath);
            return JsonSerializer.Deserialize<List<CountryRecord>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public async Task SaveUserStateAsync(UserPreferencesData state)
    {
        try
        {
            var json = JsonSerializer.Serialize(state, JsonOptions);
            await File.WriteAllTextAsync(_statePath, json);
        }
        catch
        {
            // Ignore write errors so the UI keeps running.
        }
    }

    // Falls back to default settings if no save file exists yet or if JSON is broken.
    public async Task<UserPreferencesData> LoadUserStateAsync()
    {
        if (!File.Exists(_statePath))
            return new UserPreferencesData();

        try
        {
            var json = await File.ReadAllTextAsync(_statePath);
            return JsonSerializer.Deserialize<UserPreferencesData>(json, JsonOptions) ?? new UserPreferencesData();
        }
        catch (JsonException)
        {
            return new UserPreferencesData();
        }
    }

    // Copies the picked image into AppDataDirectory because external picker paths can expire.
    public async Task<string?> ImportCustomAvatarAsync()
    {
        var result = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "Select a profile or explorer image",
            FileTypes = FilePickerFileType.Images
        });

        if (result is null)
            return null;

        var ext = Path.GetExtension(result.FileName);
        if (string.IsNullOrWhiteSpace(ext))
            ext = ".png";

        var destPath = Path.Combine(FileSystem.AppDataDirectory, $"custom_avatar{ext}");
        await using var source = await result.OpenReadAsync();
        await using var destination = File.Create(destPath);
        await source.CopyToAsync(destination);
        return destPath;
    }
}