using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MyEnglishAI.Application.Abstractions;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Application.Conversations;
using MyEnglishAI.Application.Vocabulary;
using MyEnglishAI.Domain;
using MyEnglishAI.Infrastructure.Persistence;

namespace MyEnglishAI.Tests;

/// <summary>A clock the test moves by hand, in UTC so results do not depend on the machine.</summary>
public class TestClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 1, 10, 9, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => Now;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

/// <summary>A real, migrated SQLite database held in memory.</summary>
public sealed class TestDatabase : IDbContextFactory<AppDbContext>, IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public TestDatabase()
    {
        _connection.Open();
        using var db = CreateDbContext();
        db.Database.Migrate();
    }

    public AppDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    public void Dispose() => _connection.Dispose();
}

public class FakeCoach : IEnglishCoach
{
    public bool IsEnabled => true;
    public bool Fails { get; set; }
    public List<VocabularyDraft> Suggestions { get; set; } = [];
    public WritingFeedback Feedback { get; set; } = new(80, "Fixed.", "Tốt.", []);
    public IReadOnlyList<ConversationMessage> LastHistory { get; private set; } = [];

    public Task<VocabularyDraft> DescribeWordAsync(string word, Topic topic, CancellationToken ct = default) =>
        Answer(TestData.Draft(word));

    public Task<IReadOnlyList<VocabularyDraft>> SuggestWordsAsync(
        Topic topic, int count, IReadOnlyList<string> knownWords, CancellationToken ct = default) =>
        Answer<IReadOnlyList<VocabularyDraft>>(Suggestions);

    public Task<WritingFeedback> ReviewWritingAsync(string text, CancellationToken ct = default) => Answer(Feedback);

    public Task<CoachReply> ReplyAsync(ConversationScenario scenario, IReadOnlyList<ConversationMessage> history,
        string learnerText, CancellationToken ct = default)
    {
        LastHistory = history;
        return Answer(new CoachReply("Great. What happened next?", "I fixed it.", "Dùng thì quá khứ."));
    }

    private Task<T> Answer<T>(T value) =>
        Fails ? Task.FromException<T>(new AiUnavailableException("AI lỗi.")) : Task.FromResult(value);
}

public static class TestData
{
    public static VocabularyDraft Draft(string word, string? meaning = null) => new()
    {
        Word = word,
        PartOfSpeech = "noun",
        Ipa = "tɛst",
        MeaningVi = meaning ?? $"nghĩa của {word}",
        PronunciationHintVi = "tét",
        Topic = Topic.OfficeEnglish,
        Collocations = ["a test", "A test", " "],
        Examples = [new() { English = "This is a test.", Vietnamese = "Đây là bài kiểm tra." }],
    };

    public static List<VocabularyItem> Items(int count) =>
        Enumerable.Range(1, count).Select(i => Draft($"word{i}").ToItem(new TestClock())).ToList();
}
