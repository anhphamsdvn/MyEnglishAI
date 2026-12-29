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

    public static string Vi(this PatternGroup group) => group switch
    {
        PatternGroup.ShortVowel => "Nguyên âm ngắn",
        PatternGroup.SilentE => "Chữ e câm ở cuối từ",
        PatternGroup.VowelTeam => "Cặp nguyên âm",
        PatternGroup.RControlled => "Nguyên âm đi với r",
        PatternGroup.ConsonantDigraph => "Phụ âm ghép",
        PatternGroup.SilentLetter => "Phụ âm câm",
        PatternGroup.Ending => "Đuôi từ",
        _ => group.ToString(),
    };

    public static string Vi(this WordPartKind kind) => kind switch
    {
        WordPartKind.Prefix => "Tiền tố (đứng đầu từ)",
        WordPartKind.Root => "Gốc từ",
        WordPartKind.Suffix => "Hậu tố (đứng cuối từ)",
        _ => kind.ToString(),
    };

    public static string Vi(this DrillKind kind) => kind switch
    {
        DrillKind.Sound => "Luyện âm khó",
        DrillKind.Sentence => "Câu theo tình huống",
        DrillKind.Passage => "Đoạn văn học thuộc",
        DrillKind.Custom => "Câu của tôi",
        _ => kind.ToString(),
    };

    public static string Progress(this SpeakingDrill drill) => drill.LastCompletedOn is { } day
        ? $"Đã luyện {drill.CompletedCount} lần, gần nhất {day:dd/MM/yyyy}"
        : "Chưa luyện";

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
