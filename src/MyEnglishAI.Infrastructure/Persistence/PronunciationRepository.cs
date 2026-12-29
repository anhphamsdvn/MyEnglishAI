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
}
