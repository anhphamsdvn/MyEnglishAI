using MyEnglishAI.Application.Abstractions;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Pronunciation;

/// <summary>A listen-and-type exercise: one word of one spelling pattern.</summary>
public record SpellingExercise(SpellingPattern Pattern, int WordIndex)
{
    public SpellingWord Word => Pattern.Words[WordIndex];

    public bool IsCorrect(string response) =>
        VocabularyItem.Normalize(response) == VocabularyItem.Normalize(Word.Word);
}

public class SpellingService(IPronunciationRepository repository, IStudyLogRepository logs, TimeProvider time)
{
    public const int MaxResponseLength = 100;

    public Task<IReadOnlyList<AlphabetLetter>> GetLettersAsync(CancellationToken ct = default) =>
        repository.GetLettersAsync(ct);

    public Task<IReadOnlyList<SpellingPattern>> GetPatternsAsync(CancellationToken ct = default) =>
        repository.GetPatternsAsync(ct);

    /// <summary>Picks a random word from one pattern, or from all of them.</summary>
    /// <param name="previousWord">A word not to repeat straight away.</param>
    public async Task<SpellingExercise> PickAsync(int? patternId, string? previousWord, CancellationToken ct = default)
    {
        IReadOnlyList<SpellingPattern> patterns = patternId is { } id
            ? [await repository.GetPatternAsync(id, ct) ?? throw NotFound()]
            : await repository.GetPatternsAsync(ct);

        var all = patterns.SelectMany(p => p.Words.Select((_, i) => new SpellingExercise(p, i))).ToList();
        var fresh = all.Where(e => e.Word.Word != previousWord).ToList();
        var choices = fresh.Count > 0 ? fresh : all;
        return choices.Count > 0 ? choices[Random.Shared.Next(choices.Count)] : throw NotFound();
    }

    public async Task<SpellingExercise> GetAsync(int patternId, int wordIndex, CancellationToken ct = default) =>
        await repository.GetPatternAsync(patternId, ct) is { } pattern && wordIndex >= 0 && wordIndex < pattern.Words.Count
            ? new SpellingExercise(pattern, wordIndex)
            : throw NotFound();

    public async Task<bool> AnswerAsync(SpellingExercise exercise, string? response, CancellationToken ct = default)
    {
        var correct = exercise.IsCorrect(Guard.RequiredText(response, "từ bạn nghe được", MaxResponseLength));
        await logs.AddAsync(
            new StudyLog { Date = time.Today(), Activity = StudyActivity.Spelling, IsCorrect = correct }, ct);
        return correct;
    }

    private static InputValidationException NotFound() => new("Không tìm thấy bài đánh vần này.");
}
