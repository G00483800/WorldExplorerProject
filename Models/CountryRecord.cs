// Models/CountryRecord.cs
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WorldExplorer.Models;

// Represents one country entry from countries-2026.json.
// Implements INotifyPropertyChanged so the Favourite button in CollectionView updates immediately.
public sealed class CountryRecord : INotifyPropertyChanged
{
    [JsonPropertyName("cca3")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public NameInfo? Name { get; set; }

    [JsonPropertyName("capital")]
    public List<string>? Capital { get; set; }

    [JsonPropertyName("region")]
    public string? Region { get; set; }

    [JsonPropertyName("subregion")]
    public string? Subregion { get; set; }

    [JsonPropertyName("population")]
    public long Population { get; set; }

    [JsonPropertyName("area")]
    public double? Area { get; set; }

    [JsonPropertyName("flags")]
    public FlagInfo? Flags { get; set; }

    // Flexible converter handles arrays, dictionaries, or null without crashing.
    [JsonPropertyName("languages")]
    [JsonConverter(typeof(FlexibleLanguagesConverter))]
    public List<string>? Languages { get; set; }

    // Flexible converter handles arrays, dicts of CurrencyInfo, or string maps.
    [JsonPropertyName("currencies")]
    [JsonConverter(typeof(FlexibleCurrenciesConverter))]
    public List<CurrencyInfo>? Currencies { get; set; }

    [JsonPropertyName("borders")]
    public List<string>? Borders { get; set; }

    [JsonPropertyName("latlng")]
    public List<double>? LatLng { get; set; }

    // Fallback name so UI labels never go blank if JSON omits "common".
    [JsonIgnore]
    public string DisplayName => Name?.Common ?? Name?.Official ?? "Unknown Country";

    // Some territories have no capital city in the dataset.
    [JsonIgnore]
    public string CapitalDisplay =>
        Capital is { Count: > 0 } ? string.Join(", ", Capital) : "N/A";

    [JsonIgnore]
    public string RegionDisplay =>
        string.IsNullOrWhiteSpace(Region) ? "Unknown" : Region;

    // Prefer PNG for reliable MAUI Image loading; fall back to SVG if PNG is missing.
    [JsonIgnore]
    public string FlagUrl =>
        !string.IsNullOrWhiteSpace(Flags?.Png) ? Flags.Png :
        !string.IsNullOrWhiteSpace(Flags?.Svg) ? Flags.Svg : string.Empty;

    [JsonIgnore]
    public string LanguagesDisplay =>
        Languages is { Count: > 0 } ? string.Join(", ", Languages) : "None listed";

    [JsonIgnore]
    public string CurrenciesDisplay =>
        Currencies is { Count: > 0 }
            ? string.Join(", ", Currencies.Select(c =>
            {
                var name = string.IsNullOrWhiteSpace(c.Name) ? "Unknown" : c.Name;
                return string.IsNullOrWhiteSpace(c.Symbol) ? name : $"{name} ({c.Symbol})";
            }))
            : "None listed";

    private bool _isFavourite;

    public event PropertyChangedEventHandler? PropertyChanged;

    // Marked [JsonIgnore] so cache JSON only stores dataset fields, not UI state.
    [JsonIgnore]
    public bool IsFavourite
    {
        get => _isFavourite;
        set
        {
            if (_isFavourite == value) return;
            _isFavourite = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FavouriteButtonText));
        }
    }

    [JsonIgnore]
    public string FavouriteButtonText => IsFavourite ? "★ Fav" : "☆ Fav";

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed class NameInfo
{
    [JsonPropertyName("common")]
    public string? Common { get; set; }

    [JsonPropertyName("official")]
    public string? Official { get; set; }
}

public sealed class FlagInfo
{
    [JsonPropertyName("png")]
    public string? Png { get; set; }

    [JsonPropertyName("svg")]
    public string? Svg { get; set; }

    [JsonPropertyName("alt")]
    public string? Alt { get; set; }
}

public sealed class CurrencyInfo
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("symbol")]
    public string? Symbol { get; set; }
}

// Reads languages whether JSON uses a string array, an object/dictionary, or null.
public sealed class FlexibleLanguagesConverter : JsonConverter<List<string>?>
{
    public override List<string>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        var results = new List<string>();

        if (reader.TokenType == JsonTokenType.StartArray)
        {
            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            {
                if (reader.TokenType == JsonTokenType.String)
                {
                    var val = reader.GetString();
                    if (!string.IsNullOrWhiteSpace(val))
                        results.Add(val);
                }
                else if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
                {
                    using var doc = JsonDocument.ParseValue(ref reader);
                    ExtractStrings(doc.RootElement, results);
                }
            }
            return results;
        }

        if (reader.TokenType == JsonTokenType.StartObject)
        {
            using var doc = JsonDocument.ParseValue(ref reader);
            ExtractStrings(doc.RootElement, results);
            return results;
        }

        reader.Skip();
        return null;
    }

    private static void ExtractStrings(JsonElement element, List<string> results)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                var s = element.GetString();
                if (!string.IsNullOrWhiteSpace(s))
                    results.Add(s);
                break;

            case JsonValueKind.Object:
                foreach (var prop in element.EnumerateObject())
                    ExtractStrings(prop.Value, results);
                break;

            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                    ExtractStrings(item, results);
                break;
        }
    }

    public override void Write(Utf8JsonWriter writer, List<string>? value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, options);
}

// Reads currencies whether JSON uses a dict of CurrencyInfo, a JSON array, or string maps.
public sealed class FlexibleCurrenciesConverter : JsonConverter<List<CurrencyInfo>?>
{
    private static readonly JsonSerializerOptions ItemOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public override List<CurrencyInfo>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;
        var results = new List<CurrencyInfo>();

        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in root.EnumerateArray())
                AddFromElement(item, fallbackKey: null, results);
            return results;
        }

        if (root.ValueKind == JsonValueKind.Object)
        {
            // Handle a single CurrencyInfo object directly if ever present.
            if (root.TryGetProperty("name", out _))
            {
                AddFromElement(root, fallbackKey: null, results);
                return results;
            }

            foreach (var prop in root.EnumerateObject())
                AddFromElement(prop.Value, prop.Name, results);

            return results;
        }

        return null;
    }

    private static void AddFromElement(JsonElement el, string? fallbackKey, List<CurrencyInfo> results)
    {
        switch (el.ValueKind)
        {
            case JsonValueKind.Object:
                var info = el.Deserialize<CurrencyInfo>(ItemOptions) ?? new CurrencyInfo();
                if (string.IsNullOrWhiteSpace(info.Name))
                    info.Name = fallbackKey;
                results.Add(info);
                break;

            case JsonValueKind.String:
                var text = el.GetString();
                if (!string.IsNullOrWhiteSpace(text))
                    results.Add(new CurrencyInfo { Name = text });
                break;
        }
    }

    public override void Write(Utf8JsonWriter writer, List<CurrencyInfo>? value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, options);
}