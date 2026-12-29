using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Helpers;
using Anthropic.Models.Beta.Messages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MyEnglishAI.Application.Abstractions;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Application.Conversations;
using MyEnglishAI.Application.Vocabulary;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Infrastructure.Ai;

public class ClaudeEnglishCoach(IOptions<ClaudeOptions> options, ILogger<ClaudeEnglishCoach> logger) : IEnglishCoach
{
    private const int MaxTokens = 16000;
    private const int MaxKnownWordsInPrompt = 500;

    public bool IsEnabled => options.Value.Enabled;

    // Lazy: the app must start and work offline even when no credentials exist.
    private readonly Lazy<AnthropicClient> _client = new(() =>
        string.IsNullOrWhiteSpace(options.Value.ApiKey)
            ? new AnthropicClient()
            : new AnthropicClient { ApiKey = options.Value.ApiKey });

    public async Task<VocabularyDraft> DescribeWordAsync(string word, Topic topic, CancellationToken ct = default)
    {
        var card = await AskAsync<WordCard>(
            CoachPrompts.Vocabulary,
            [User($"Topic: {CoachPrompts.TopicName(topic)}\nWrite one card for: {word}")],
            Effort.Low, ct);
        return ToDraft(card, topic);
    }

    public async Task<IReadOnlyList<VocabularyDraft>> SuggestWordsAsync(
        Topic topic, int count, IReadOnlyList<string> knownWords, CancellationToken ct = default)
    {
        var known = string.Join(", ", knownWords.Take(MaxKnownWordsInPrompt));
        var result = await AskAsync<WordCardList>(
            CoachPrompts.Vocabulary,
            [User($"""
                Topic: {CoachPrompts.TopicName(topic)}
                Write {count} cards for the most useful intermediate-level words or phrases for this topic.
                The learner already has these, so do not repeat them: {known}
                """)],
            Effort.Low, ct);
        return result.Words.Select(card => ToDraft(card, topic)).ToList();
    }

    public async Task<WritingFeedback> ReviewWritingAsync(string text, CancellationToken ct = default)
    {
        var result = await AskAsync<WritingReviewResult>(
            CoachPrompts.Writing, [User($"<learner_text>\n{text}\n</learner_text>")], Effort.Medium, ct);
        return new WritingFeedback(result.Score, result.CorrectedText, result.SummaryVi,
            result.Corrections.Select(c => new WritingCorrection
            {
                Original = c.Original,
                Corrected = c.Corrected,
                ExplanationVi = c.ExplanationVi,
            }).ToList());
    }

    public async Task<CoachReply> ReplyAsync(
        ConversationScenario scenario, IReadOnlyList<ConversationMessage> history, string learnerText, CancellationToken ct = default)
    {
        // The coach speaks first in the app, but the API needs the first message to come from the user.
        List<BetaMessageParam> messages = [User("(The learner has arrived. Begin the role-play.)")];
        foreach (var message in history)
        {
            messages.Add(message.Role == MessageRole.Learner
                ? User(message.Text)
                : new BetaAssistantMessageParam { Content = message.Text });
        }
        messages.Add(User(learnerText));

        var result = await AskAsync<ConversationTurnResult>(CoachPrompts.Conversation(scenario), messages, Effort.Low, ct);
        if (string.IsNullOrWhiteSpace(result.Reply))
            throw new AiUnavailableException("AI trả về nội dung trống. Vui lòng thử lại.");
        return new CoachReply(result.Reply, NullIfBlank(result.BetterVersion), NullIfBlank(result.FeedbackVi));
    }

    private async Task<T> AskAsync<T>(string system, List<BetaMessageParam> messages, Effort effort, CancellationToken ct)
        where T : class, new()
    {
        if (!IsEnabled)
            throw new AiUnavailableException("Tính năng AI đang tắt.");

        try
        {
            var response = await _client.Value.Beta.Messages.Create(new MessageCreateParams
            {
                Model = options.Value.Model,
                MaxTokens = MaxTokens,
                System = system,
                Messages = messages,
                OutputConfig = new BetaOutputConfig
                {
                    Effort = effort,
                    Format = StructuredOutput.CreateBetaJsonFormat<T>(),
                },
                // If a safety classifier declines, the API retries on its recommended fallback model.
                Fallbacks = new Default(),
                Betas = ["server-side-fallback-2026-07-01"],
            }, ct);

            if (response.StopReason != "end_turn")
            {
                logger.LogWarning("Claude stopped with {StopReason}", response.StopReason?.Raw());
                throw new AiUnavailableException(response.StopReason == "refusal"
                    ? "AI từ chối xử lý nội dung này. Hãy thử nội dung khác."
                    : "AI chưa trả lời trọn vẹn. Vui lòng thử lại.");
            }

            var json = response.Content.Select(b => b.Value).OfType<BetaTextBlock>().LastOrDefault()?.Text;
            return (json is null ? null : StructuredOutput.Parse<T>(json))
                ?? throw new AiUnavailableException("AI trả về nội dung trống. Vui lòng thử lại.");
        }
        catch (Exception ex) when (ex is not AiUnavailableException && !ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Claude request failed");
            throw new AiUnavailableException(Describe(ex), ex);
        }
    }

    private static string Describe(Exception ex) => ex switch
    {
        AnthropicUnauthorizedException or AnthropicForbiddenException =>
            "Chưa có API key, hoặc key không đúng. Xem phần \"Bật tính năng AI\" trong README.",
        AnthropicNotFoundException => "Không tìm thấy model Claude đã cấu hình. Kiểm tra mục Claude:Model.",
        AnthropicRateLimitException => "Đã vượt giới hạn gọi AI. Vui lòng đợi một phút rồi thử lại.",
        AnthropicBadRequestException => "Claude API từ chối yêu cầu. Kiểm tra số dư tài khoản và xem log để biết chi tiết.",
        AnthropicServiceException => "Dịch vụ AI đang gặp sự cố. Vui lòng thử lại sau.",
        AnthropicIOException or HttpRequestException => "Không kết nối được tới dịch vụ AI. Kiểm tra mạng rồi thử lại.",
        TaskCanceledException => "AI phản hồi quá lâu. Vui lòng thử lại.",
        JsonException => "AI trả về dữ liệu không đúng định dạng. Vui lòng thử lại.",
        _ => "Không gọi được AI. Nếu chưa cấu hình API key, xem phần \"Bật tính năng AI\" trong README.",
    };

    private static BetaMessageParam User(string text) => new BetaUserMessageParam { Content = text };

    private static string? NullIfBlank(string text) => string.IsNullOrWhiteSpace(text) ? null : text;

    private static VocabularyDraft ToDraft(WordCard card, Topic topic) => new()
    {
        Word = card.Word,
        PartOfSpeech = card.PartOfSpeech,
        Ipa = card.Ipa,
        MeaningVi = card.MeaningVi,
        PronunciationHintVi = card.PronunciationHintVi,
        Topic = topic,
        Collocations = card.Collocations,
        Examples = card.Examples.Select(e => new ExampleSentence { English = e.English, Vietnamese = e.Vietnamese }).ToList(),
    };
}
