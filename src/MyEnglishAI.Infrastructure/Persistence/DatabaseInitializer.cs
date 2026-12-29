using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using MyEnglishAI.Application.Vocabulary;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Infrastructure.Persistence;

/// <summary>Applies migrations and loads each built-in word list and lesson file into the database once.</summary>
public class DatabaseInitializer(IDbContextFactory<AppDbContext> factory, TimeProvider time)
{
    private const string FirstBatch = "starter-vocabulary.json";
    private static readonly string[] Batches = [FirstBatch, "starter-vocabulary-2.json"];
    private const string PronunciationBatch = "pronunciation.json";
    private const string SpeakingBatch = "word-parts-and-drills.json";
    private const string SecondSpeakingBatch = "speaking-drills-2.json";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await db.Database.MigrateAsync(ct);

        var loaded = await db.SeedBatches.Select(b => b.Name).ToListAsync(ct);
        var words = (await db.VocabularyItems.Select(v => v.NormalizedWord).ToListAsync(ct)).ToHashSet();
        // Databases created before batches were recorded already received the first list.
        var hasFirstBatch = words.Count > 0;

        foreach (var name in Batches.Except(loaded))
        {
            if (name != FirstBatch || !hasFirstBatch)
            {
                foreach (var draft in await ReadAsync<List<VocabularyDraft>>(name, ct))
                {
                    if (words.Add(VocabularyItem.Normalize(draft.Word)))
                        db.Add(draft.ToItem(time));
                }
            }
            db.Add(new SeedBatch { Name = name });
        }

        if (!loaded.Contains(PronunciationBatch))
        {
            var lessons = await ReadAsync<PronunciationLessons>(PronunciationBatch, ct);
            db.AddRange(lessons.Letters);
            db.AddRange(lessons.Patterns);
            db.AddRange(lessons.Families);
            db.Add(new SeedBatch { Name = PronunciationBatch });
        }
        if (!loaded.Contains(SpeakingBatch))
        {
            var lessons = await ReadAsync<SpeakingLessons>(SpeakingBatch, ct);
            db.AddRange(lessons.WordParts);
            db.AddRange(lessons.Drills);
            db.Add(new SeedBatch { Name = SpeakingBatch });
        }
        await db.SaveChangesAsync(ct);

        // Runs after the save above because it also completes drills from the earlier file.
        if (!loaded.Contains(SecondSpeakingBatch))
        {
            var lessons = await ReadAsync<MoreDrills>(SecondSpeakingBatch, ct);
            var existing = await db.SpeakingDrills.ToListAsync(ct);
            foreach (var guide in lessons.Guides)
            {
                if (existing.Find(d => d.Title == guide.Title) is { } drill)
                    (drill.Kind, drill.GuideVi) = (DrillKind.Sound, guide.GuideVi);
            }
            db.AddRange(lessons.Drills);
            db.Add(new SpeakingDrill
            {
                Kind = DrillKind.Custom,
                Title = "Câu của tôi",
                FocusVi = "Những câu bạn tự thêm từ công việc và cuộc sống của mình.",
            });
            db.Add(new SeedBatch { Name = SecondSpeakingBatch });
            await db.SaveChangesAsync(ct);
        }
    }

    private record PronunciationLessons(
        List<AlphabetLetter> Letters, List<SpellingPattern> Patterns, List<WordFamily> Families);

    private record SpeakingLessons(List<WordPart> WordParts, List<SpeakingDrill> Drills);

    private record DrillGuide(string Title, string GuideVi);

    private record MoreDrills(List<DrillGuide> Guides, List<SpeakingDrill> Drills);

    private static async Task<T> ReadAsync<T>(string name, CancellationToken ct)
    {
        await using var stream = typeof(DatabaseInitializer).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The built-in file {name} is missing.");
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, ct)
            ?? throw new InvalidOperationException($"The built-in file {name} is empty.");
    }
}
