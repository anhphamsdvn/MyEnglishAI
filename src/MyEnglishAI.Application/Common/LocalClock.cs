namespace MyEnglishAI.Application.Common;

public static class LocalClock
{
    /// <summary>The learner's calendar day; streaks and due dates follow local midnight.</summary>
    public static DateOnly Today(this TimeProvider time) => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    public static DateTime UtcDateTime(this TimeProvider time) => time.GetUtcNow().UtcDateTime;
}
