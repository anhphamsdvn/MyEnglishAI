using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Abstractions;

public interface IVocabularyRepository
{
    Task<IReadOnlyList<VocabularyItem>> SearchAsync(string? search, Topic? topic, CancellationToken ct = default);
    Task<VocabularyItem?> GetAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetWordsAsync(Topic topic, CancellationToken ct = default);

    /// <summary>Adds the item; returns false when the word already exists.</summary>
    Task<bool> TryAddAsync(VocabularyItem item, CancellationToken ct = default);

    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface IReviewRepository
{
    /// <summary>Already-studied items due on or before the given day, oldest first.</summary>
    Task<IReadOnlyList<VocabularyItem>> GetDueAsync(DateOnly today, CancellationToken ct = default);
    Task<IReadOnlyList<VocabularyItem>> GetNewAsync(int count, CancellationToken ct = default);
    Task<int> CountIntroducedOnAsync(DateOnly day, CancellationToken ct = default);

    /// <summary>Applies a rating to the stored card and logs it atomically. Null if the item is gone.</summary>
    Task<VocabularyItem?> RateAsync(int vocabularyItemId, ReviewRating rating, DateOnly today, CancellationToken ct = default);
}

public interface IStudyLogRepository
{
    Task AddAsync(StudyLog log, CancellationToken ct = default);
    Task<IReadOnlyList<DateOnly>> GetStudyDatesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<StudyLog>> GetSinceAsync(DateOnly from, CancellationToken ct = default);
}

public interface IWritingRepository
{
    Task AddAsync(WritingSubmission submission, StudyLog log, CancellationToken ct = default);
    Task<IReadOnlyList<WritingSubmission>> GetRecentAsync(int count, CancellationToken ct = default);
}

public interface IConversationRepository
{
    Task AddAsync(ConversationSession session, CancellationToken ct = default);
    Task<ConversationSession?> GetAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<ConversationSession>> GetRecentAsync(int count, CancellationToken ct = default);
    Task AddTurnAsync(ConversationMessage learner, ConversationMessage coach, StudyLog log, CancellationToken ct = default);
}

/// <summary>Built-in pronunciation lessons, plus drill progress and the learner's own drill sentences.</summary>
public interface IPronunciationRepository
{
    Task<IReadOnlyList<AlphabetLetter>> GetLettersAsync(CancellationToken ct = default);
    Task<IReadOnlyList<SpellingPattern>> GetPatternsAsync(CancellationToken ct = default);
    Task<SpellingPattern?> GetPatternAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<WordFamily>> GetFamiliesAsync(CancellationToken ct = default);
    Task<WordFamily?> GetFamilyAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<WordPart>> GetWordPartsAsync(CancellationToken ct = default);
    Task<WordPart?> GetWordPartAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<SpeakingDrill>> GetDrillsAsync(CancellationToken ct = default);
    Task<SpeakingDrill?> GetDrillAsync(int id, CancellationToken ct = default);

    /// <summary>Counts a finished drill and logs it atomically. False if the drill does not exist.</summary>
    Task<bool> CompleteDrillAsync(int id, StudyLog log, CancellationToken ct = default);

    /// <summary>Replaces the sentences of a drill.</summary>
    Task SaveSentencesAsync(int drillId, IReadOnlyList<DrillSentence> sentences, CancellationToken ct = default);
}
