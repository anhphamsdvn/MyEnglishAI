namespace MyEnglishAI.Infrastructure.Ai;

// Shapes the model must answer in. The SDK derives the JSON schemas from these classes.

public class WordCard
{
    public string Word { get; set; } = "";
    public string PartOfSpeech { get; set; } = "";
    public string Ipa { get; set; } = "";
    public string MeaningVi { get; set; } = "";
    public string PronunciationHintVi { get; set; } = "";
    public List<string> Collocations { get; set; } = [];
    public List<WordCardExample> Examples { get; set; } = [];
}

public class WordCardExample
{
    public string English { get; set; } = "";
    public string Vietnamese { get; set; } = "";
}

public class WordCardList
{
    public List<WordCard> Words { get; set; } = [];
}

public class WritingReviewResult
{
    public int Score { get; set; }
    public string CorrectedText { get; set; } = "";
    public string SummaryVi { get; set; } = "";
    public List<WritingReviewCorrection> Corrections { get; set; } = [];
}

public class WritingReviewCorrection
{
    public string Original { get; set; } = "";
    public string Corrected { get; set; } = "";
    public string ExplanationVi { get; set; } = "";
}

public class ConversationTurnResult
{
    public string Reply { get; set; } = "";
    public string BetterVersion { get; set; } = "";
    public string FeedbackVi { get; set; } = "";
}
