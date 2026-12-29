using MyEnglishAI.Application.Common;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Vocabulary;

/// <summary>Editable vocabulary data, typed by the learner or written by AI, before it is saved.</summary>
public class VocabularyDraft
{
    public string Word { get; set; } = "";
    public string PartOfSpeech { get; set; } = "";
    public string Ipa { get; set; } = "";
    public string MeaningVi { get; set; } = "";
    public string PronunciationHintVi { get; set; } = "";
    public Topic Topic { get; set; }
    public List<string> Collocations { get; set; } = [];
    public List<ExampleSentence> Examples { get; set; } = [];

    /// <summary>Validates the draft and turns it into a new item that is due today.</summary>
    public VocabularyItem ToItem(TimeProvider time)
    {
        var word = Guard.RequiredText(Word, "từ vựng", 100);
        var ipa = Guard.RequiredText(Ipa, "phiên âm IPA", 150).Trim('/', ' ');
        if (ipa.Length == 0)
            throw new InputValidationException("Vui lòng nhập phiên âm IPA.");

        var examples = Examples
            .Where(e => !string.IsNullOrWhiteSpace(e.English))
            .Select(e => new ExampleSentence
            {
                English = Guard.RequiredText(e.English, "câu ví dụ", 500),
                Vietnamese = Guard.RequiredText(e.Vietnamese, "bản dịch câu ví dụ", 500),
            })
            .ToList();
        if (examples.Count == 0)
            throw new InputValidationException("Vui lòng nhập ít nhất một câu ví dụ.");

        return new VocabularyItem
        {
            Word = word,
            NormalizedWord = VocabularyItem.Normalize(word),
            PartOfSpeech = Guard.RequiredText(PartOfSpeech, "từ loại", 50),
            Ipa = $"/{ipa}/",
            MeaningVi = Guard.RequiredText(MeaningVi, "nghĩa tiếng Việt", 300),
            PronunciationHintVi = Guard.RequiredText(PronunciationHintVi, "gợi ý phát âm", 150),
            Topic = Guard.DefinedEnum(Topic, "chủ đề"),
            Collocations = Collocations
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => Guard.RequiredText(c, "collocation", 150))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            Examples = examples,
            CreatedAtUtc = time.UtcDateTime(),
            Card = ReviewCard.CreateNew(time.Today()),
        };
    }
}
