using MyEnglishAI.Application.Abstractions;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Application.Vocabulary;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Pronunciation;

/// <param name="KnownWords">Normalized words already in the learner's vocabulary.</param>
public record WordPartList(IReadOnlyList<WordPart> Parts, IReadOnlySet<string> KnownWords)
{
    public bool IsKnown(string word) => KnownWords.Contains(VocabularyItem.Normalize(word));
}

public class WordPartService(
    IPronunciationRepository repository, IVocabularyRepository vocabularyRepository, VocabularyService vocabulary)
{
    public const int MaxSearchLength = 100;

    /// <summary>Finds word parts by the part itself, one of its words, or a meaning.</summary>
    public async Task<WordPartList> SearchAsync(string? search, CancellationToken ct = default)
    {
        search = search?.Trim();
        if (search?.Length > MaxSearchLength)
            throw new InputValidationException($"Từ khóa tìm kiếm dài tối đa {MaxSearchLength} ký tự.");

        var parts = await repository.GetWordPartsAsync(ct);
        if (!string.IsNullOrEmpty(search))
            parts = parts.Where(p => Matches(p, search)).ToList();

        var known = (await vocabularyRepository.GetWordsAsync(Topic.DailyCommunication, ct))
            .Select(VocabularyItem.Normalize).ToHashSet();
        return new WordPartList(parts, known);
    }

    /// <summary>Copies a word into the learner's vocabulary, so it joins the daily reviews.</summary>
    public async Task<string> AddToVocabularyAsync(int partId, string? word, CancellationToken ct = default)
    {
        var part = await repository.GetWordPartAsync(partId, ct);
        var member = part?.Words.Find(w => w.Word == word)
            ?? throw new InputValidationException("Không tìm thấy từ này trong nhóm gốc từ.");
        await vocabulary.AddAsync(member.ToDraft(part.Topic), ct);
        return member.Word;
    }

    private static bool Matches(WordPart part, string search) =>
        part.Words.SelectMany(w => new[] { w.Word, w.MeaningVi })
            .Append(part.Part).Append(part.MeaningVi)
            .Any(text => text.Contains(search, StringComparison.CurrentCultureIgnoreCase));
}
