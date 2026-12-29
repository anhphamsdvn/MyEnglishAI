namespace MyEnglishAI.Domain;

public class VocabularyItem
{
    public int Id { get; set; }
    public required string Word { get; set; }

    /// <summary>Lower-cased word, used to keep entries unique.</summary>
    public required string NormalizedWord { get; set; }

    public required string PartOfSpeech { get; set; }

    /// <summary>American English IPA, including the slashes.</summary>
    public required string Ipa { get; set; }

    public required string MeaningVi { get; set; }
    public required string PronunciationHintVi { get; set; }
    public Topic Topic { get; set; }
    public List<string> Collocations { get; set; } = [];
    public List<ExampleSentence> Examples { get; set; } = [];
    public DateTime CreatedAtUtc { get; set; }
    public ReviewCard Card { get; set; } = null!;

    public static string Normalize(string word) =>
        string.Join(' ', word.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
}

public class ExampleSentence
{
    public required string English { get; set; }
    public required string Vietnamese { get; set; }
}
