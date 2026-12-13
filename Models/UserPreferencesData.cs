namespace WorldExplorer.Models;

// Saved locally in AppDataDirectory as JSON so favourites, settings, and quiz scores survive restarts.
public sealed class UserPreferencesData
{
    public bool IsDarkTheme { get; set; }
    public bool UseCompactNumbers { get; set; } = true;
    public string DefaultRegion { get; set; } = "All";
    public string DefaultSort { get; set; } = "Name";
    public int QuizQuestionCount { get; set; } = 10;
    public string? CustomAvatarPath { get; set; } // Local copy of the user's picked image.
    public List<string> FavouriteCodes { get; set; } = [];
    public List<QuizAttempt> QuizHistory { get; set; } = [];
}
