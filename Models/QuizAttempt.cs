namespace WorldExplorer.Models;

// Stores one finished quiz round so we can show history and calculate stats.
public sealed class QuizAttempt
{
    public DateTime CompletedUtc { get; set; } = DateTime.UtcNow;
    public int Score { get; set; }
    public int TotalQuestions { get; set; }

    // Safe percentage calculation (avoids dividing by zero).
    public double Percentage => TotalQuestions == 0 ? 0 : (double)Score / TotalQuestions * 100.0;
}
