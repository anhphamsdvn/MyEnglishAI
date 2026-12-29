using MyEnglishAI.Domain;

namespace MyEnglishAI.Tests;

public class ReviewCardTests
{
    private static readonly DateOnly Today = new(2026, 1, 10);

    [Fact]
    public void Good_ratings_space_reviews_further_apart()
    {
        var card = ReviewCard.CreateNew(Today);
        var intervals = new List<int>();
        var day = Today;
        for (var i = 0; i < 4; i++)
        {
            card.Rate(ReviewRating.Good, day);
            intervals.Add(card.IntervalDays);
            Assert.Equal(day.AddDays(card.IntervalDays), card.DueOn);
            day = card.DueOn;
        }
        Assert.Equal([1, 3, 8, 20], intervals);
    }

    [Fact]
    public void Again_resets_progress_and_keeps_the_card_due_today()
    {
        var card = ReviewCard.CreateNew(Today);
        card.Rate(ReviewRating.Good, Today);
        card.Rate(ReviewRating.Again, Today.AddDays(1));

        Assert.Equal((0, 0, 1), (card.Repetitions, card.IntervalDays, card.Lapses));
        Assert.Equal(Today.AddDays(1), card.DueOn);
        Assert.Equal(Today, card.FirstReviewedOn);
    }

    [Fact]
    public void First_failure_of_a_new_card_is_not_a_lapse()
    {
        var card = ReviewCard.CreateNew(Today);
        card.Rate(ReviewRating.Again, Today);
        Assert.Equal(0, card.Lapses);
        Assert.False(card.IsNew);
    }

    [Fact]
    public void Ease_never_drops_below_the_minimum()
    {
        var card = ReviewCard.CreateNew(Today);
        for (var i = 0; i < 20; i++) card.Rate(ReviewRating.Again, Today);
        Assert.Equal(ReviewCard.MinimumEase, card.EaseFactor);
    }

    [Fact]
    public void Interval_is_capped()
    {
        var card = ReviewCard.CreateNew(Today);
        for (var i = 0; i < 30; i++) card.Rate(ReviewRating.Easy, Today);
        Assert.Equal(ReviewCard.MaximumIntervalDays, card.IntervalDays);
    }

    [Fact]
    public void Better_ratings_never_give_shorter_intervals()
    {
        var card = ReviewCard.CreateNew(Today);
        for (var i = 0; i < 8; i++)
        {
            var next = Enum.GetValues<ReviewRating>().Select(card.NextIntervalDays).ToList();
            Assert.Equal(next.Order(), next);
            card.Rate(i % 2 == 0 ? ReviewRating.Hard : ReviewRating.Good, Today);
        }
    }
}
