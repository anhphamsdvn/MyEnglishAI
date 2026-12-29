namespace MyEnglishAI.Domain;

/// <summary>Spaced-repetition state of one vocabulary item (SM-2 variant).</summary>
public class ReviewCard
{
    public const double InitialEase = 2.5;
    public const double MinimumEase = 1.3;
    public const int MaximumIntervalDays = 365;
    public const int MasteredIntervalDays = 21;

    public int Id { get; set; }
    public int VocabularyItemId { get; set; }
    public int Repetitions { get; private set; }
    public int IntervalDays { get; private set; }
    public double EaseFactor { get; private set; } = InitialEase;
    public int Lapses { get; private set; }
    public DateOnly DueOn { get; private set; }
    public DateOnly? FirstReviewedOn { get; private set; }

    private ReviewCard() { }

    public static ReviewCard CreateNew(DateOnly today) => new() { DueOn = today };

    public bool IsNew => FirstReviewedOn is null;

    public void Rate(ReviewRating rating, DateOnly today)
    {
        var interval = NextIntervalDays(rating);

        switch (rating)
        {
            case ReviewRating.Again:
                if (!IsNew) Lapses++;
                Repetitions = 0;
                EaseFactor = Math.Max(MinimumEase, EaseFactor - 0.20);
                break;
            case ReviewRating.Hard:
                Repetitions++;
                EaseFactor = Math.Max(MinimumEase, EaseFactor - 0.15);
                break;
            case ReviewRating.Good:
                Repetitions++;
                break;
            case ReviewRating.Easy:
                Repetitions++;
                EaseFactor += 0.15;
                break;
        }

        IntervalDays = interval;
        DueOn = today.AddDays(interval);
        FirstReviewedOn ??= today;
    }

    /// <summary>Days until the next review for a rating; 0 means again today.</summary>
    public int NextIntervalDays(ReviewRating rating)
    {
        double days = rating switch
        {
            ReviewRating.Again => 0,
            ReviewRating.Hard => Repetitions == 0 ? 1 : Math.Max(IntervalDays + 1, IntervalDays * 1.2),
            ReviewRating.Good => Repetitions switch
            {
                0 => 1,
                1 => Math.Max(3, IntervalDays + 1),
                _ => Math.Max(IntervalDays + 1, IntervalDays * EaseFactor),
            },
            ReviewRating.Easy => Repetitions switch
            {
                0 => 3,
                1 => Math.Max(6, IntervalDays + 2),
                _ => Math.Max(IntervalDays + 2, IntervalDays * EaseFactor * 1.3),
            },
            _ => throw new ArgumentOutOfRangeException(nameof(rating), rating, null),
        };

        return (int)Math.Min(MaximumIntervalDays, Math.Round(days, MidpointRounding.AwayFromZero));
    }
}
