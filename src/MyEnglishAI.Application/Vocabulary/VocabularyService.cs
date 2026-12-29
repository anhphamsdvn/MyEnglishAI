using MyEnglishAI.Application.Abstractions;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Vocabulary;

public class VocabularyService(IVocabularyRepository repository, IEnglishCoach coach, TimeProvider time)
{
    public const int MaxSuggestions = 10;
    public const int MaxImportRows = 2000;

    public bool AiEnabled => coach.IsEnabled;

    public Task<IReadOnlyList<VocabularyItem>> SearchAsync(string? search, Topic? topic, CancellationToken ct = default)
    {
        search = search?.Trim();
        if (search?.Length > 100)
            throw new InputValidationException("Từ khóa tìm kiếm dài tối đa 100 ký tự.");
        return repository.SearchAsync(string.IsNullOrEmpty(search) ? null : search, topic, ct);
    }

    public async Task AddAsync(VocabularyDraft draft, CancellationToken ct = default)
    {
        var item = draft.ToItem(time);
        if (!await repository.TryAddAsync(item, ct))
            throw new InputValidationException($"Từ \"{item.Word}\" đã có trong danh sách.");
    }

    /// <summary>Adds every valid row; words that already exist and invalid rows are reported, not fatal.</summary>
    public async Task<ImportResult> ImportAsync(string csv, CancellationToken ct = default)
    {
        var rows = VocabularyCsv.Parse(csv);
        if (rows.Count > MaxImportRows)
            throw new InputValidationException($"Mỗi lần chỉ nhập tối đa {MaxImportRows} từ.");

        int added = 0, duplicates = 0;
        var errors = new List<string>();
        foreach (var row in rows)
        {
            try
            {
                if (await repository.TryAddAsync(VocabularyCsv.ToDraft(row).ToItem(time), ct))
                    added++;
                else
                    duplicates++;
            }
            catch (InputValidationException ex)
            {
                errors.Add($"Dòng {row.LineNumber}: {ex.Message}");
            }
        }
        return new ImportResult(added, duplicates, errors);
    }

    public Task DeleteAsync(int id, CancellationToken ct = default) => repository.DeleteAsync(id, ct);

    /// <summary>Asks AI to fill in a word. Nothing is saved until the learner accepts the draft.</summary>
    public async Task<VocabularyDraft> DescribeWithAiAsync(string? word, Topic topic, CancellationToken ct = default)
    {
        var text = Guard.RequiredText(word, "từ vựng", 100);
        Guard.DefinedEnum(topic, "chủ đề");
        var draft = await coach.DescribeWordAsync(text, topic, ct);
        draft.Topic = topic;
        return draft;
    }

    public async Task<IReadOnlyList<VocabularyDraft>> SuggestWithAiAsync(Topic topic, int count, CancellationToken ct = default)
    {
        Guard.DefinedEnum(topic, "chủ đề");
        if (count is < 1 or > MaxSuggestions)
            throw new InputValidationException($"Số từ gợi ý phải từ 1 đến {MaxSuggestions}.");

        var known = await repository.GetWordsAsync(topic, ct);
        var drafts = await coach.SuggestWordsAsync(topic, count, known, ct);

        var seen = known.Select(VocabularyItem.Normalize).ToHashSet();
        var fresh = drafts.Where(d => seen.Add(VocabularyItem.Normalize(d.Word))).Take(count).ToList();
        foreach (var draft in fresh)
            draft.Topic = topic;
        return fresh;
    }
}
