using WorldExplorer.Models;
using WorldExplorer.Services;

namespace WorldExplorer.Pages;

// Interactive geography quiz page that tracks round progress, scores, and past attempts
public partial class ChallengePage : ContentPage
{
    private readonly CountryDataService _dataService;
    private readonly LocalStorageService _storage;
    private readonly QuizEngine _quizEngine;

    private List<QuizQuestion> _questions = [];
    private UserPreferencesData _prefs = new();
    private int _currentIndex; // Zero-based index of the active question
    private int _score; // Correct answers in the current round
    private bool _awaitingNext; // True after answering, waiting to advance or finish

    public ChallengePage(
        CountryDataService dataService,
        LocalStorageService storage,
        QuizEngine quizEngine)
    {
        InitializeComponent();
        _dataService = dataService;
        _storage = storage;
        _quizEngine = quizEngine;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        // Reload saved history and question count preference before updating stats
        _prefs = await _storage.LoadUserStateAsync();
        RefreshStats();
    }

    // Rebuilds history list and summary metrics (attempts, best %, average %)
    private void RefreshStats()
    {
        var history = _prefs.QuizHistory.OrderByDescending(h => h.CompletedUtc).ToList();
        HistoryView.ItemsSource = history;
        AttemptsCountLabel.Text = history.Count.ToString();

        // Avoid Max/Average exceptions when no attempts have been recorded yet
        if (history.Count == 0)
        {
            BestScoreLabel.Text = "0%";
            AverageScoreLabel.Text = "0%";
            return;
        }

        BestScoreLabel.Text = $"{history.Max(h => h.Percentage):0}%";
        AverageScoreLabel.Text = $"{history.Average(h => h.Percentage):0}%";
    }

    // Handles starting a new quiz, advancing to the next question, or finishing the round
    private async void OnStartOrNextClicked(object sender, EventArgs e)
    {
        if (_awaitingNext)
        {
            _currentIndex++;
            _awaitingNext = false;

            if (_currentIndex >= _questions.Count)
                await FinishQuizAsync();
            else
                ShowQuestion();

            return;
        }
        // Load countries and generate a fresh question set using the saved count
        var (countries, _, _) = await _dataService.LoadCountriesAsync();
        _questions = _quizEngine.BuildQuestions(countries, _prefs.QuizQuestionCount);

        if (_questions.Count == 0)
        {
            PromptLabel.Text = "Load countries first before starting the challenge.";
            return;
        }
        // Reset round state and render the first question
        _currentIndex = 0;
        _score = 0;
        ShowQuestion();
    }

    // Binds the current QuizQuestion to the prompt, optional flag image, and answer buttons
    private void ShowQuestion()
    {
        var q = _questions[_currentIndex];
        ProgressLabel.Text = $"Question {_currentIndex + 1} of {_questions.Count}";
        CurrentScoreLabel.Text = $"Score: {_score}";
        PromptLabel.Text = q.Prompt;
        FeedbackLabel.Text = string.Empty;

        // Only show the flag control when the question includes an image URL
        QuestionFlagImage.IsVisible = !string.IsNullOrWhiteSpace(q.FlagUrl);
        QuestionFlagImage.Source = string.IsNullOrWhiteSpace(q.FlagUrl) ? null : q.FlagUrl;

        // Configure answer buttons for the available options and re-enable them
        var buttons = new[] { Option0Button, Option1Button, Option2Button, Option3Button };
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].IsVisible = i < q.Options.Count;
            buttons[i].IsEnabled = true;
            if (i < q.Options.Count)
                buttons[i].Text = q.Options[i];
        }

        StartOrNextButton.IsVisible = false;
    }

    // Evaluates the selected answer, locks options, and reveals the next/finish action
    private void OnAnswerClicked(object sender, EventArgs e)
    {
        if (sender is not Button clicked)
            return;

        var q = _questions[_currentIndex];
        var isCorrect = string.Equals(clicked.Text, q.CorrectAnswer, StringComparison.OrdinalIgnoreCase);

        if (isCorrect)
        {
            _score++;
            FeedbackLabel.Text = "Correct!";
        }
        else
        {
            FeedbackLabel.Text = $"Not quite — the right answer is {q.CorrectAnswer}.";
        }

        CurrentScoreLabel.Text = $"Score: {_score}";

        // Lock all answer buttons so the user cannot re-answer the same question
        Option0Button.IsEnabled = false;
        Option1Button.IsEnabled = false;
        Option2Button.IsEnabled = false;
        Option3Button.IsEnabled = false;

        _awaitingNext = true;
        StartOrNextButton.Text = _currentIndex == _questions.Count - 1 ? "Finish Round" : "Next Question";
        StartOrNextButton.IsVisible = true;
    }

    // Persists the completed QuizAttempt, refreshes stats, and resets the quiz UI
    private async Task FinishQuizAsync()
    {
        _prefs.QuizHistory.Add(new QuizAttempt
        {
            CompletedUtc = DateTime.UtcNow,
            Score = _score,
            TotalQuestions = _questions.Count
        });

        await _storage.SaveUserStateAsync(_prefs);
        RefreshStats();

        // Hide active question controls and offer a replay button
        PromptLabel.Text = $"Round complete! You scored {_score} out of {_questions.Count}.";
        QuestionFlagImage.IsVisible = false;
        Option0Button.IsVisible = false;
        Option1Button.IsVisible = false;
        Option2Button.IsVisible = false;
        Option3Button.IsVisible = false;

        StartOrNextButton.Text = "Play Again";
        StartOrNextButton.IsVisible = true;
    }
}
