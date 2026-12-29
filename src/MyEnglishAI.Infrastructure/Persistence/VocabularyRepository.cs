using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MyEnglishAI.Application.Abstractions;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Infrastructure.Persistence;

public class VocabularyRepository(IDbContextFactory<AppDbContext> factory) : IVocabularyRepository
{
    private const int SqliteConstraintUnique = 2067;

    public async Task<IReadOnlyList<VocabularyItem>> SearchAsync(string? search, Topic? topic, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var query = db.VocabularyItems.AsNoTracking();
        if (topic is not null)
            query = query.Where(v => v.Topic == topic);
        if (search is not null)
        {
            var pattern = $"%{search.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_")}%";
            query = query.Where(v => EF.Functions.Like(v.Word, pattern, @"\") || EF.Functions.Like(v.MeaningVi, pattern, @"\"));
        }
        return await query.OrderBy(v => v.NormalizedWord).ToListAsync(ct);
    }

    public async Task<VocabularyItem?> GetAsync(int id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.VocabularyItems.AsNoTracking().SingleOrDefaultAsync(v => v.Id == id, ct);
    }

    public async Task<IReadOnlyList<string>> GetWordsAsync(Topic topic, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        // All topics: a word is unique across the whole list, but this topic's words come first.
        return await db.VocabularyItems.OrderByDescending(v => v.Topic == topic).ThenBy(v => v.Id)
            .Select(v => v.Word).ToListAsync(ct);
    }

    public async Task<bool> TryAddAsync(VocabularyItem item, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        db.Add(item);
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteConstraintUnique })
        {
            return false;
        }
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await db.VocabularyItems.Where(v => v.Id == id).ExecuteDeleteAsync(ct);
    }
}
