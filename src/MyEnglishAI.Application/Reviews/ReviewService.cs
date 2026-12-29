using MyEnglishAI.Application.Abstractions;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Reviews;

public class ReviewService(IReviewRepository repository, TimeProvider time)
{
    public const int NewCardsPerDay = 10;

    /// <summary>Today's queue: overdue cards first, then new words up to the daily limit.</summary>
    public async Task<IReadOnlyList<VocabularyItem>> GetTodayQueueAsync(CancellationToken ct = default)
    {
        var today = time.Today();
        var due = await repository.GetDueAsync(today, ct);
        var allowance = NewCardsPerDay - await repository.CountIntroducedOnAsync(today, ct);
        if (allowance <= 0)
            return due;
        return [.. due, .. await repository.GetNewAsync(allowance, ct)];
    }

    public async Task<VocabularyItem> RateAsync(int vocabularyItemId, ReviewRating rating, CancellationToken ct = default)
    {
        Guard.DefinedEnum(rating, "đánh giá");
        return await repository.RateAsync(vocabularyItemId, rating, time.Today(), ct)
            ?? throw new InputValidationException("Từ này không còn trong danh sách.");
    }
}
