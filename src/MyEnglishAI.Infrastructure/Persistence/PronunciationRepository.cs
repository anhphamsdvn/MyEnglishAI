using Microsoft.EntityFrameworkCore;
using MyEnglishAI.Application.Abstractions;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Infrastructure.Persistence;

public class PronunciationRepository(IDbContextFactory<AppDbContext> factory) : IPronunciationRepository
{
    public async Task<IReadOnlyList<AlphabetLetter>> GetLettersAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.AlphabetLetters.AsNoTracking().OrderBy(l => l.Letter).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<SpellingPattern>> GetPatternsAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.SpellingPatterns.AsNoTracking().OrderBy(p => p.Group).ThenBy(p => p.Id).ToListAsync(ct);
    }

    public async Task<SpellingPattern?> GetPatternAsync(int id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.SpellingPatterns.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<IReadOnlyList<WordFamily>> GetFamiliesAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.WordFamilies.AsNoTracking().OrderBy(f => f.Root).ToListAsync(ct);
    }

    public async Task<WordFamily?> GetFamilyAsync(int id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.WordFamilies.AsNoTracking().SingleOrDefaultAsync(f => f.Id == id, ct);
    }

    public async Task<IReadOnlyList<WordPart>> GetWordPartsAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.WordParts.AsNoTracking().OrderBy(p => p.Kind).ThenBy(p => p.Id).ToListAsync(ct);
    }

    public async Task<WordPart?> GetWordPartAsync(int id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.WordParts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<SpeakingDrill>> GetDrillsAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.SpeakingDrills.AsNoTracking().OrderBy(d => d.Id).ToListAsync(ct);
    }

    public async Task<SpeakingDrill?> GetDrillAsync(int id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.SpeakingDrills.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<bool> CompleteDrillAsync(int id, StudyLog log, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        if (await db.SpeakingDrills.SingleOrDefaultAsync(d => d.Id == id, ct) is not { } drill)
            return false;

        drill.CompletedCount++;
        drill.LastCompletedOn = log.Date;
        db.Add(log);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task SaveSentencesAsync(int drillId, IReadOnlyList<DrillSentence> sentences, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var drill = await db.SpeakingDrills.SingleAsync(d => d.Id == drillId, ct);
        drill.Sentences = [.. sentences];
        await db.SaveChangesAsync(ct);
    }
}
