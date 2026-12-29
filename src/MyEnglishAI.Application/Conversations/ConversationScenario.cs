using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Conversations;

/// <param name="CoachRole">Who the AI plays, in English; used in the prompt.</param>
public record ConversationScenario(
    string Id, Topic Topic, string TitleVi, string DescriptionVi, string CoachRole, string OpeningLine);

public static class ConversationScenarios
{
    public static IReadOnlyList<ConversationScenario> All { get; } =
    [
        new("small-talk", Topic.DailyCommunication, "Làm quen, trò chuyện", "Nói chuyện với một người hàng xóm mới.",
            "a friendly new neighbor making small talk",
            "Hi there! I just moved in next door. I'm Sam. How long have you lived here?"),
        new("restaurant", Topic.DailyCommunication, "Gọi món ở nhà hàng", "Hỏi thực đơn, gọi món và thanh toán.",
            "a server at a casual American restaurant",
            "Good evening, and welcome! Can I get you something to drink while you look at the menu?"),
        new("airport", Topic.DailyCommunication, "Ở sân bay", "Làm thủ tục và xử lý chuyến bay bị hoãn.",
            "an airline check-in agent; the learner's connecting flight is delayed",
            "Good morning! May I see your passport, please? Where are you flying today?"),
        new("standup", Topic.OfficeEnglish, "Họp standup", "Báo cáo tiến độ và nêu vướng mắc.",
            "a scrum master running a daily stand-up",
            "Morning! Let's get started. What did you work on yesterday, and is anything blocking you?"),
        new("incident", Topic.OfficeEnglish, "Báo cáo sự cố hệ thống", "Giải thích sự cố cho một quản lý không rành kỹ thuật.",
            "a non-technical business director asking about a system outage this morning",
            "Hi, thanks for joining. Our sales team couldn't log in this morning. Can you tell me what happened?"),
        new("vendor", Topic.OfficeEnglish, "Đàm phán với nhà cung cấp", "Thương lượng giá, thời hạn và SLA.",
            "a software vendor's account manager negotiating a license renewal",
            "Thanks for meeting with me. I've sent over our renewal quote. What do you think of it?"),
        new("interview-intro", Topic.ItManagerInterview, "Phỏng vấn: giới thiệu bản thân", "Kinh nghiệm, điểm mạnh và lý do ứng tuyển.",
            "an HR manager interviewing the learner for an IT Manager position",
            "Thank you for coming in today. To start, could you tell me about yourself and your current role?"),
        new("interview-leadership", Topic.ItManagerInterview, "Phỏng vấn: lãnh đạo đội nhóm", "Câu hỏi tình huống, trả lời theo mô hình STAR.",
            "a head of technology asking behavioral questions about leadership for an IT Manager position",
            "Let's talk about leadership. Tell me about a time you had to handle a conflict within your team."),
        new("interview-strategy", Topic.ItManagerInterview, "Phỏng vấn: chiến lược IT", "Ngân sách, bảo mật, cloud và quản lý rủi ro.",
            "a CIO asking an IT Manager candidate about budgets, security, cloud migration and risk",
            "I'd like to understand how you think. How would you prioritize IT projects with a limited budget?"),
    ];

    public static ConversationScenario? Find(string id) => All.FirstOrDefault(s => s.Id == id);
}
