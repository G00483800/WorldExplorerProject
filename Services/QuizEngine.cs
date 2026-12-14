// Services/QuizEngine.cs
using WorldExplorer.Models;

namespace WorldExplorer.Services;

public sealed record QuizQuestion(
    string Prompt,
    string? FlagUrl,
    IReadOnlyList<string> Options,
    string CorrectAnswer);

// Builds mixed geography questions while skipping countries missing required fields.
public sealed class QuizEngine
{
    private readonly Random _rng = Random.Shared;

    public List<QuizQuestion> BuildQuestions(IReadOnlyList<CountryRecord> pool, int count)
    {
        var valid = pool.Where(c => !string.IsNullOrWhiteSpace(c.DisplayName)).ToList();
        if (valid.Count < 4)
            return [];

        var questions = new List<QuizQuestion>();
        var targetCount = Math.Min(count, valid.Count);

        for (int i = 0; i < targetCount; i++)
        {
            // Rotate question types so each round feels varied.
            var mode = i % 4;
            var target = valid[_rng.Next(valid.Count)];

            var question = mode switch
            {
                0 when !string.IsNullOrWhiteSpace(target.FlagUrl) => BuildMultipleChoice(
                    "Which country does this flag belong to?",
                    target.FlagUrl,
                    valid.Select(c => c.DisplayName),
                    target.DisplayName),

                1 when target.Capital is { Count: > 0 } => BuildMultipleChoice(
                    $"What is the capital of {target.DisplayName}?",
                    null,
                    valid.Where(c => c.Capital is { Count: > 0 }).Select(c => c.Capital![0]),
                    target.Capital[0]),

                2 when target.Area is > 0 => BuildLargestAreaQuestion(valid),

                _ => BuildMultipleChoice(
                    $"Which region is {target.DisplayName} in?",
                    null,
                    valid.Select(c => c.RegionDisplay),
                    target.RegionDisplay)
            };

            questions.Add(question);
        }

        return questions;
    }

    // Picks 3 wrong answers that don't duplicate the right answer, then shuffles all 4.
    private QuizQuestion BuildMultipleChoice(
        string prompt,
        string? flagUrl,
        IEnumerable<string> candidatePool,
        string correct)
    {
        var distractors = candidatePool
            .Where(x => !string.Equals(x, correct, StringComparison.OrdinalIgnoreCase))
            .Distinct()
            .OrderBy(_ => _rng.Next())
            .Take(3)
            .ToList();

        var options = distractors.Append(correct).OrderBy(_ => _rng.Next()).ToList();
        return new QuizQuestion(prompt, flagUrl, options, correct);
    }

    private QuizQuestion BuildLargestAreaQuestion(List<CountryRecord> valid)
    {
        var picks = valid
            .Where(c => c.Area is > 0)
            .OrderBy(_ => _rng.Next())
            .Take(4)
            .ToList();

        var winner = picks.MaxBy(c => c.Area ?? 0)!;
        var options = picks.Select(c => c.DisplayName).OrderBy(_ => _rng.Next()).ToList();
        return new QuizQuestion(
            "Which of these countries has the largest area?",
            null,
            options,
            winner.DisplayName);
    }
}