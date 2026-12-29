using MyEnglishAI.Application.Abstractions;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Application.Vocabulary;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Pronunciation;

/// <param name="KnownWords">Normalized words already in the learner's vocabulary.</param>
public record WordFamilyList(IReadOnlyList<WordFamily> Families, IReadOnlySet<string> KnownWords)
{
    public bool IsKnown(string word) => KnownWords.Contains(VocabularyItem.Normalize(word));
}

public class WordFamilyService(
    IPronunciationRepository repository, IVocabularyRepository vocabularyRepository, VocabularyService vocabulary)
{
    public const int MaxSearchLength = 100;

    /// <summary>Finds families by any of their words, related words or meanings.</summary>
    public async Task<WordFamilyList> SearchAsync(string? search, CancellationToken ct = default)
    {
        search = search?.Trim();
        if (search?.Length > MaxSearchLength)
            throw new InputValidationException($"Từ khóa tìm kiếm dài tối đa {MaxSearchLength} ký tự.");

        var families = await repository.GetFamiliesAsync(ct);
        if (!string.IsNullOrEmpty(search))
            families = families.Where(f => Matches(f, search)).ToList();

        var known = (await vocabularyRepository.GetWordsAsync(Topic.DailyCommunication, ct))
            .Select(VocabularyItem.Normalize).ToHashSet();
        return new WordFamilyList(families, known);
    }

    /// <summary>Copies a family word into the learner's vocabulary, so it joins the daily reviews.</summary>
    public async Task<string> AddToVocabularyAsync(int familyId, string? word, CancellationToken ct = default)
    {
        var family = await repository.GetFamilyAsync(familyId, ct);
        var member = family?.Members.Find(m => m.Word == word)
            ?? throw new InputValidationException("Không tìm thấy từ này trong nhóm từ.");

        await vocabulary.AddAsync(new VocabularyDraft
        {
            Word = member.Word,
            PartOfSpeech = member.PartOfSpeech,
            Ipa = member.Ipa,
            MeaningVi = member.MeaningVi,
            PronunciationHintVi = member.PronunciationHintVi,
            Topic = family.Topic,
            Examples = [member.Example],
        }, ct);
        return member.Word;
    }

    private static bool Matches(WordFamily family, string search) =>
        family.Members.Select(m => m.Word)
            .Concat(family.Members.Select(m => m.MeaningVi))
            .Concat(family.Related.Select(r => r.Word))
            .Concat(family.Related.Select(r => r.MeaningVi))
            .Append(family.MeaningVi)
            .Any(text => text.Contains(search, StringComparison.CurrentCultureIgnoreCase));
}
