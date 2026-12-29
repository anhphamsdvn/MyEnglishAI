using MyEnglishAI.Domain;

namespace MyEnglishAI.Web.Models;

public static class Labels
{
    public static string Vi(this Topic topic) => topic switch
    {
        Topic.DailyCommunication => "Giao tiếp hằng ngày",
        Topic.OfficeEnglish => "Tiếng Anh công sở",
        Topic.ItManagerInterview => "Phỏng vấn IT Manager",
        _ => topic.ToString(),
    };

    public static string Interval(int days) => days switch
    {
        0 => "hôm nay",
        < 30 => $"{days} ngày",
        < 365 => $"{days / 30} tháng",
        _ => "1 năm",
    };

    /// <summary>Formats a stored UTC time in the learner's time zone.</summary>
    public static string ToLocal(this DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime().ToString("dd/MM/yyyy HH:mm");
}
