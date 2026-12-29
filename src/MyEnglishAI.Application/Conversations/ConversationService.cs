using MyEnglishAI.Application.Abstractions;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Conversations;

public class ConversationService(IConversationRepository repository, IEnglishCoach coach, TimeProvider time)
{
    public const int MaxMessageLength = 1000;

    /// <summary>Older messages are left out of the AI request to bound its cost.</summary>
    public const int HistoryLimit = 40;

    public async Task<ConversationSession> StartAsync(string scenarioId, CancellationToken ct = default)
    {
        var scenario = FindScenario(scenarioId);
        var session = new ConversationSession
        {
            ScenarioId = scenario.Id,
            StartedAtUtc = time.UtcDateTime(),
            Messages = [new ConversationMessage { Role = MessageRole.Coach, Text = scenario.OpeningLine }],
        };
        await repository.AddAsync(session, ct);
        return session;
    }

    public Task<ConversationSession?> GetAsync(int id, CancellationToken ct = default) => repository.GetAsync(id, ct);

    public Task<IReadOnlyList<ConversationSession>> GetRecentAsync(CancellationToken ct = default) =>
        repository.GetRecentAsync(8, ct);

    /// <summary>Sends one learner message. Nothing is stored if the AI call fails, so it can be retried.</summary>
    public async Task SendAsync(int sessionId, string? text, CancellationToken ct = default)
    {
        var learnerText = Guard.RequiredText(text, "tin nhắn", MaxMessageLength);
        var session = await repository.GetAsync(sessionId, ct)
            ?? throw new InputValidationException("Không tìm thấy cuộc hội thoại.");

        var history = session.Messages.TakeLast(HistoryLimit).ToList();
        var reply = await coach.ReplyAsync(FindScenario(session.ScenarioId), history, learnerText, ct);

        await repository.AddTurnAsync(
            new ConversationMessage
            {
                ConversationSessionId = sessionId,
                Role = MessageRole.Learner,
                Text = learnerText,
                BetterVersion = reply.BetterVersion,
                FeedbackVi = reply.FeedbackVi,
            },
            new ConversationMessage { ConversationSessionId = sessionId, Role = MessageRole.Coach, Text = reply.Reply },
            new StudyLog { Date = time.Today(), Activity = StudyActivity.Conversation },
            ct);
    }

    private static ConversationScenario FindScenario(string id) =>
        ConversationScenarios.Find(id) ?? throw new InputValidationException("Tình huống hội thoại không tồn tại.");
}
