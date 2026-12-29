using MyEnglishAI.Application.Abstractions;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Application.Reviews;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Dashboard;

public record TopicProgress(Topic Topic, int Total, int Started, int Mastered);

public record DayActivity(DateOnly Date, int Count);

public record DashboardSummary(
    int StreakDays, int CardsToday, int TotalWords, int MasteredWords,
    int? QuizAccuracyPercent, IReadOnlyList<TopicProgress> Topics, IReadOnlyList<DayActivity> LastSevenDays);

public class DashboardService(
    IVocabularyRepository vocabulary, IStudyLogRepository logs, ReviewService reviews, TimeProvider time)
{
    public async Task<DashboardSummary> GetAsync(CancellationToken ct = default)
    {
        var today = time.Today();
        var items = await vocabulary.SearchAsync(null, null, ct);
        var queue = await reviews.GetTodayQueueAsync(ct);
        var dates = await logs.GetStudyDatesAsync(ct);
        var recent = await logs.GetSinceAsync(today.AddDays(-29), ct);

        var quiz = recent.Where(l => l is { Activity: StudyActivity.Quiz, IsCorrect: not null }).ToList();
        var topics = Enum.GetValues<Topic>().Select(topic =>
        {
            var inTopic = items.Where(i => i.Topic == topic).ToList();
            return new TopicProgress(topic, inTopic.Count, inTopic.Count(i => !i.Card.IsNew), inTopic.Count(IsMastered));
        }).ToList();
        var week = Enumerable.Range(-6, 7).Select(today.AddDays)
            .Select(day => new DayActivity(day, recent.Count(l => l.Date == day))).ToList();

        return new DashboardSummary(
            CalculateStreak(dates, today), queue.Count, items.Count, items.Count(IsMastered),
            quiz.Count == 0 ? null : (int)Math.Round(100.0 * quiz.Count(l => l.IsCorrect == true) / quiz.Count),
            topics, week);
    }

    /// <summary>Consecutive study days ending today, or yesterday if today has no activity yet.</summary>
    public static int CalculateStreak(IEnumerable<DateOnly> studyDates, DateOnly today)
    {
        var dates = studyDates.ToHashSet();
        var day = dates.Contains(today) ? today : today.AddDays(-1);
        var streak = 0;
        while (dates.Contains(day))
        {
            streak++;
            day = day.AddDays(-1);
        }
        return streak;
    }

    private static bool IsMastered(VocabularyItem item) => item.Card.IntervalDays >= ReviewCard.MasteredIntervalDays;
}
