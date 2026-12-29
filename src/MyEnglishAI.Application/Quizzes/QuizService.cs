using MyEnglishAI.Application.Abstractions;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Quizzes;

public class QuizService(IVocabularyRepository vocabulary, IStudyLogRepository logs, TimeProvider time)
{
    public const int QuestionsPerQuiz = 10;

    public async Task<IReadOnlyList<QuizQuestion>> StartAsync(Topic? topic, CancellationToken ct = default) =>
        QuizGenerator.Generate(await vocabulary.SearchAsync(null, topic, ct), QuestionsPerQuiz, Random.Shared);

    /// <summary>Rebuilds a question between web requests. Null if the word was deleted meanwhile.</summary>
    public async Task<QuizQuestion?> GetQuestionAsync(
        int vocabularyItemId, QuestionKind kind, IReadOnlyList<string> choices, CancellationToken ct = default) =>
        await vocabulary.GetAsync(vocabularyItemId, ct) is { } item ? new QuizQuestion(item, kind, choices) : null;

    public async Task<bool> AnswerAsync(QuizQuestion question, string? response, CancellationToken ct = default)
    {
        var correct = question.IsCorrect(Guard.RequiredText(response, "câu trả lời", 300));
        await logs.AddAsync(new StudyLog
        {
            Date = time.Today(),
            Activity = StudyActivity.Quiz,
            VocabularyItemId = question.Item.Id,
            IsCorrect = correct,
        }, ct);
        return correct;
    }
}
