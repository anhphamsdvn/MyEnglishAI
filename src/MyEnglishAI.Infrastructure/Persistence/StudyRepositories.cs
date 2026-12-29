using Microsoft.EntityFrameworkCore;
using MyEnglishAI.Application.Abstractions;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Infrastructure.Persistence;

public class ReviewRepository(IDbContextFactory<AppDbContext> factory) : IReviewRepository
{
    public async Task<IReadOnlyList<VocabularyItem>> GetDueAsync(DateOnly today, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.VocabularyItems.AsNoTracking()
            .Where(v => v.Card.FirstReviewedOn != null && v.Card.DueOn <= today)
            .OrderBy(v => v.Card.DueOn).ThenBy(v => v.Id).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<VocabularyItem>> GetNewAsync(int count, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.VocabularyItems.AsNoTracking()
            .Where(v => v.Card.FirstReviewedOn == null).OrderBy(v => v.Id).Take(count).ToListAsync(ct);
    }

    public async Task<int> CountIntroducedOnAsync(DateOnly day, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.ReviewCards.CountAsync(c => c.FirstReviewedOn == day, ct);
    }

    public async Task<VocabularyItem?> RateAsync(int vocabularyItemId, ReviewRating rating, DateOnly today, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var item = await db.VocabularyItems.SingleOrDefaultAsync(v => v.Id == vocabularyItemId, ct);
        if (item is null)
            return null;

        item.Card.Rate(rating, today);
        db.Add(new StudyLog
        {
            Date = today,
            Activity = StudyActivity.Review,
            VocabularyItemId = item.Id,
            IsCorrect = rating != ReviewRating.Again,
        });
        await db.SaveChangesAsync(ct);
        return item;
    }
}

public class StudyLogRepository(IDbContextFactory<AppDbContext> factory) : IStudyLogRepository
{
    public async Task AddAsync(StudyLog log, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        db.Add(log);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<DateOnly>> GetStudyDatesAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.StudyLogs.Select(l => l.Date).Distinct().ToListAsync(ct);
    }

    public async Task<IReadOnlyList<StudyLog>> GetSinceAsync(DateOnly from, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.StudyLogs.AsNoTracking().Where(l => l.Date >= from).ToListAsync(ct);
    }
}

public class WritingRepository(IDbContextFactory<AppDbContext> factory) : IWritingRepository
{
    public async Task AddAsync(WritingSubmission submission, StudyLog log, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        db.Add(submission);
        db.Add(log);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<WritingSubmission>> GetRecentAsync(int count, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.WritingSubmissions.AsNoTracking().OrderByDescending(w => w.Id).Take(count).ToListAsync(ct);
    }
}

public class ConversationRepository(IDbContextFactory<AppDbContext> factory) : IConversationRepository
{
    public async Task AddAsync(ConversationSession session, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        db.Add(session);
        await db.SaveChangesAsync(ct);
    }

    public async Task<ConversationSession?> GetAsync(int id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.ConversationSessions.AsNoTracking()
            .Include(s => s.Messages.OrderBy(m => m.Id)).SingleOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task<IReadOnlyList<ConversationSession>> GetRecentAsync(int count, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.ConversationSessions.AsNoTracking()
            .Where(s => s.Messages.Any(m => m.Role == MessageRole.Learner))
            .OrderByDescending(s => s.Id).Take(count).ToListAsync(ct);
    }

    public async Task AddTurnAsync(ConversationMessage learner, ConversationMessage coach, StudyLog log, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Saved separately because message order is the id order.
        db.Add(learner);
        await db.SaveChangesAsync(ct);
        db.Add(coach);
        db.Add(log);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}
