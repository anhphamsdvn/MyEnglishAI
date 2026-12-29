using MyEnglishAI.Application.Conversations;
using MyEnglishAI.Application.Vocabulary;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Abstractions;

/// <summary>AI features. Every method throws AiUnavailableException when the service cannot answer.</summary>
public interface IEnglishCoach
{
    /// <summary>False when AI is switched off; pages then hide every AI feature.</summary>
    bool IsEnabled { get; }

    Task<VocabularyDraft> DescribeWordAsync(string word, Topic topic, CancellationToken ct = default);

    Task<IReadOnlyList<VocabularyDraft>> SuggestWordsAsync(
        Topic topic, int count, IReadOnlyList<string> knownWords, CancellationToken ct = default);

    Task<WritingFeedback> ReviewWritingAsync(string text, CancellationToken ct = default);

    Task<CoachReply> ReplyAsync(
        ConversationScenario scenario, IReadOnlyList<ConversationMessage> history, string learnerText, CancellationToken ct = default);
}

public record WritingFeedback(
    int Score, string CorrectedText, string SummaryVi, IReadOnlyList<WritingCorrection> Corrections);

public record CoachReply(string Reply, string? BetterVersion, string? FeedbackVi);
