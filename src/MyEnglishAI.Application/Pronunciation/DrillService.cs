using MyEnglishAI.Application.Abstractions;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Pronunciation;

/// <summary>One line to read aloud, cut into stressed and unstressed pieces.</summary>
public record DrillLine(IReadOnlyList<(string Text, bool Stressed)> Pieces, string? Ipa, string Vietnamese)
{
    public string English => string.Concat(Pieces.Select(p => p.Text));

    // Text between asterisks is stressed, so every second piece is.
    public static DrillLine From(DrillSentence sentence) => new(
        sentence.Marked.Split('*').Select((text, i) => (text, i % 2 == 1)).Where(p => p.text.Length > 0).ToList(),
        null, sentence.Vietnamese);
}

/// <param name="DrillId">The drill whose progress is counted; null for word parts and mixed drills.</param>
public record DrillSession(
    int? DrillId, string Title, string? FocusVi, string? GuideVi, IReadOnlyList<DrillLine> Lines);

public class DrillService(IPronunciationRepository repository, IStudyLogRepository logs, TimeProvider time)
{
    public const int MixedReflexCount = 10;
    public const int MaxCustomSentences = 200;
    public const int MaxSentenceLength = 200;

    public Task<IReadOnlyList<SpeakingDrill>> GetDrillsAsync(CancellationToken ct = default) =>
        repository.GetDrillsAsync(ct);

    public async Task<DrillSession> GetSentencesAsync(int drillId, CancellationToken ct = default)
    {
        var drill = await FindAsync(drillId, ct);
        return new DrillSession(drill.Id, drill.Title, drill.FocusVi, drill.GuideVi, Lines(drill.Sentences));
    }

    /// <summary>Drills the words of one word part, each followed by its example sentence.</summary>
    public async Task<DrillSession> GetWordPartAsync(int partId, CancellationToken ct = default)
    {
        var part = await repository.GetWordPartAsync(partId, ct)
            ?? throw new InputValidationException("Không tìm thấy gốc từ này.");
        return new DrillSession(null, part.Part, part.NoteVi, null, part.Words.SelectMany(w => new DrillLine[]
        {
            new([(w.Word, true)], w.Ipa, w.MeaningVi),
            new([(w.Example.English, false)], null, w.Example.Vietnamese),
        }).ToList());
    }

    /// <summary>Shuffled sentences to say from their Vietnamese meaning: one drill, or a mix of all except passages.</summary>
    public async Task<DrillSession> GetReflexAsync(int? drillId, CancellationToken ct = default)
    {
        if (drillId is { } id)
        {
            var drill = await FindAsync(id, ct);
            return new DrillSession(drill.Id, drill.Title, null, null, Lines(Shuffle(drill.Sentences)));
        }

        var all = (await repository.GetDrillsAsync(ct)).Where(d => d.Kind != DrillKind.Passage).SelectMany(d => d.Sentences);
        return new DrillSession(null, "Câu ngẫu nhiên", null, null, Lines(Shuffle(all).Take(MixedReflexCount)));
    }

    /// <summary>Records a finished drill in its own progress, if it has one, and in the study streak.</summary>
    public async Task CompleteAsync(int? drillId, CancellationToken ct = default)
    {
        var log = new StudyLog { Date = time.Today(), Activity = StudyActivity.Speaking };
        if (drillId is not { } id)
            await logs.AddAsync(log, ct);
        else if (!await repository.CompleteDrillAsync(id, log, ct))
            throw DrillNotFound();
    }

    /// <summary>Adds the learner's own sentence. Words between asterisks are stressed.</summary>
    public async Task AddCustomSentenceAsync(string? english, string? vietnamese, CancellationToken ct = default)
    {
        var marked = Guard.RequiredText(english, "câu tiếng Anh", MaxSentenceLength);
        var meaning = Guard.RequiredText(vietnamese, "nghĩa tiếng Việt", MaxSentenceLength);
        if (marked.Count(c => c == '*') % 2 != 0)
            throw new InputValidationException("Mỗi từ cần nhấn phải nằm giữa hai dấu *, ví dụ: *Nice* to *meet* you.");
        if (!marked.Any(char.IsLetter))
            throw new InputValidationException("Câu tiếng Anh phải có chữ.");

        var drill = await GetCustomAsync(ct);
        if (drill.Sentences.Count >= MaxCustomSentences)
            throw new InputValidationException($"Chỉ lưu được tối đa {MaxCustomSentences} câu của bạn.");
        if (drill.Sentences.Any(s => PlainText(s.Marked) == PlainText(marked)))
            throw new InputValidationException("Câu này đã có trong danh sách của bạn.");

        await repository.SaveSentencesAsync(drill.Id,
            [.. drill.Sentences, new DrillSentence { Marked = marked, Vietnamese = meaning }], ct);
    }

    public async Task DeleteCustomSentenceAsync(string? marked, CancellationToken ct = default)
    {
        var drill = await GetCustomAsync(ct);
        await repository.SaveSentencesAsync(drill.Id, drill.Sentences.Where(s => s.Marked != marked).ToList(), ct);
    }

    public async Task<SpeakingDrill> GetCustomAsync(CancellationToken ct = default) =>
        (await repository.GetDrillsAsync(ct)).FirstOrDefault(d => d.Kind == DrillKind.Custom) ?? throw DrillNotFound();

    private async Task<SpeakingDrill> FindAsync(int id, CancellationToken ct)
    {
        var drill = await repository.GetDrillAsync(id, ct) ?? throw DrillNotFound();
        return drill.Sentences.Count > 0
            ? drill
            : throw new InputValidationException("Bài này chưa có câu nào. Hãy thêm câu trước khi luyện.");
    }

    private static InputValidationException DrillNotFound() => new("Không tìm thấy bài luyện này.");

    private static string PlainText(string marked) => VocabularyItem.Normalize(marked.Replace("*", ""));

    private static List<DrillLine> Lines(IEnumerable<DrillSentence> sentences) => sentences.Select(DrillLine.From).ToList();

    private static DrillSentence[] Shuffle(IEnumerable<DrillSentence> sentences)
    {
        var shuffled = sentences.ToArray();
        Random.Shared.Shuffle(shuffled);
        return shuffled;
    }
}
