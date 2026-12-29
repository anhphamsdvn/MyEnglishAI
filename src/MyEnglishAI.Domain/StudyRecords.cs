namespace MyEnglishAI.Domain;

/// <summary>One completed learning action; the source of streaks and accuracy.</summary>
public class StudyLog
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public StudyActivity Activity { get; set; }
    public int? VocabularyItemId { get; set; }

    /// <summary>Null for activities that are not right or wrong.</summary>
    public bool? IsCorrect { get; set; }
}

public class WritingSubmission
{
    public int Id { get; set; }
    public required string OriginalText { get; set; }
    public required string CorrectedText { get; set; }
    public int Score { get; set; }
    public required string SummaryVi { get; set; }
    public List<WritingCorrection> Corrections { get; set; } = [];
    public DateTime CreatedAtUtc { get; set; }
}

public class WritingCorrection
{
    public required string Original { get; set; }
    public required string Corrected { get; set; }
    public required string ExplanationVi { get; set; }
}

public class ConversationSession
{
    public int Id { get; set; }
    public required string ScenarioId { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public List<ConversationMessage> Messages { get; set; } = [];
}

public class ConversationMessage
{
    public int Id { get; set; }
    public int ConversationSessionId { get; set; }
    public MessageRole Role { get; set; }
    public required string Text { get; set; }

    /// <summary>A more natural version of a learner message, when one is useful.</summary>
    public string? BetterVersion { get; set; }

    public string? FeedbackVi { get; set; }
}
