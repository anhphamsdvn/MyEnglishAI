using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Application.Conversations;
using MyEnglishAI.Application.Dashboard;
using MyEnglishAI.Application.Quizzes;
using MyEnglishAI.Application.Reviews;
using MyEnglishAI.Application.Vocabulary;
using MyEnglishAI.Application.Writing;
using MyEnglishAI.Domain;
using MyEnglishAI.Infrastructure.Ai;
using MyEnglishAI.Infrastructure.Persistence;

namespace MyEnglishAI.Tests;

/// <summary>Services running against a real SQLite database; only the clock and the AI are replaced.</summary>
public sealed class ServiceTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly TestClock _clock = new();
    private readonly FakeCoach _coach = new();
    private readonly VocabularyService _vocabulary;
    private readonly ReviewService _reviews;
    private readonly StudyLogRepository _logs;

    public ServiceTests()
    {
        _vocabulary = new(new VocabularyRepository(_db), _coach, _clock);
        _reviews = new(new ReviewRepository(_db), _clock);
        _logs = new(_db);
    }

    public void Dispose() => _db.Dispose();

    private async Task AddWordsAsync(int count)
    {
        for (var i = 1; i <= count; i++) await _vocabulary.AddAsync(TestData.Draft($"word{i}"));
    }

    [Fact]
    public async Task Starter_vocabulary_is_complete_and_loaded_once()
    {
        var initializer = new DatabaseInitializer(_db, _clock);
        await initializer.InitializeAsync();
        await initializer.InitializeAsync();

        var items = await _vocabulary.SearchAsync(null, null);
        Assert.Equal(90, items.Count);
        Assert.All(Enum.GetValues<Topic>(), t => Assert.Equal(30, items.Count(i => i.Topic == t)));
        Assert.All(items, i => Assert.True(i.Collocations.Count >= 3 && i.Examples.Count == 2, i.Word));
    }

    [Fact]
    public async Task New_word_list_reaches_an_older_database_without_restoring_deleted_words()
    {
        // An older database: some first-list words, one of the new words added by hand, no batch records.
        await _vocabulary.AddAsync(TestData.Draft("deadline"));
        await _vocabulary.AddAsync(TestData.Draft("Deploy"));
        var initializer = new DatabaseInitializer(_db, _clock);
        await initializer.InitializeAsync();
        Assert.Equal(61, (await _vocabulary.SearchAsync(null, null)).Count);

        var borrow = Assert.Single(await _vocabulary.SearchAsync("borrow", null));
        await _vocabulary.DeleteAsync(borrow.Id);
        await initializer.InitializeAsync();
        Assert.Empty(await _vocabulary.SearchAsync("borrow", null));
    }

    [Fact]
    public async Task Import_adds_valid_rows_and_reports_the_rest()
    {
        await _vocabulary.AddAsync(TestData.Draft("budget"));
        const string header = "word,partOfSpeech,ipa,meaningVi,pronunciationHintVi,topic,collocations,exampleEn,exampleVi\r\n";
        var result = await _vocabulary.ImportAsync(header
            + "server,noun,x,máy chủ,x,office,a web server|restart a server,\"Hi, \"\"Sam\"\".\",\"Chào\r\nSam\"\r\n"
            + "Budget,noun,x,ngân sách,x,office,,Hi.,Chào.\r\n\r\n"
            + "cloud,noun,x,đám mây,x,other,,Hi.,Chào.\r\n"
            + "short,row\r\n");

        Assert.Equal((1, 1), (result.Added, result.Duplicates));
        Assert.Equal(["Dòng 6", "Dòng 7"], result.Errors.Select(e => e.Split(':')[0]));
        var server = Assert.Single(await _vocabulary.SearchAsync("server", null));
        Assert.Equal(2, server.Collocations.Count);
        Assert.Equal("Hi, \"Sam\".", server.Examples[0].English);
    }

    [Theory]
    [InlineData(';')]
    [InlineData('\t')]
    public void Import_accepts_other_excel_separators(char separator)
    {
        var header = string.Join(separator, "word", "pos", "ipa", "vi", "hint", "topic", "col", "en", "exVi");
        var row = Assert.Single(VocabularyCsv.Parse('\uFEFF' + header + "\n" + string.Join(separator, "a, b", "2", "3", "4", "5", "daily", "7", "8", "9")));
        Assert.Equal("a, b", VocabularyCsv.ToDraft(row).Word);
    }

    [Theory]
    [InlineData("")]
    [InlineData("hello")]
    [InlineData("word,b,c,d,e,f,g,h,i\n\"never closed")]
    public async Task Import_rejects_files_that_do_not_match_the_template(string csv) =>
        await Assert.ThrowsAsync<InputValidationException>(() => _vocabulary.ImportAsync(csv));

    [Fact]
    public async Task Switched_off_ai_never_answers()
    {
        var coach = new ClaudeEnglishCoach(Options.Create(new ClaudeOptions()), NullLogger<ClaudeEnglishCoach>.Instance);
        Assert.False(coach.IsEnabled);
        var error = await Assert.ThrowsAsync<AiUnavailableException>(() => coach.ReviewWritingAsync("Hello"));
        Assert.Null(error.InnerException);
    }

    [Fact]
    public async Task Added_word_is_cleaned_and_can_be_searched()
    {
        await _vocabulary.AddAsync(TestData.Draft("  Deadline ", "hạn chót 100%"));

        var item = Assert.Single(await _vocabulary.SearchAsync("DEAD", Topic.OfficeEnglish));
        Assert.Equal(("Deadline", "/tɛst/"), (item.Word, item.Ipa));
        Assert.Equal(["a test"], item.Collocations);
        Assert.Single(await _vocabulary.SearchAsync("100%", null));
        Assert.Empty(await _vocabulary.SearchAsync("_", null));
        Assert.Empty(await _vocabulary.SearchAsync(null, Topic.DailyCommunication));
    }

    [Fact]
    public async Task Duplicate_word_is_rejected_whatever_its_case()
    {
        await _vocabulary.AddAsync(TestData.Draft("follow up"));
        await Assert.ThrowsAsync<InputValidationException>(() => _vocabulary.AddAsync(TestData.Draft("Follow  Up")));
    }

    [Fact]
    public async Task Incomplete_drafts_are_rejected()
    {
        var noExample = TestData.Draft("a");
        noExample.Examples = [];
        var noIpa = TestData.Draft("b");
        noIpa.Ipa = "//";
        foreach (var draft in new[] { TestData.Draft(" "), TestData.Draft(new string('x', 101)), noExample, noIpa })
            await Assert.ThrowsAsync<InputValidationException>(() => _vocabulary.AddAsync(draft));
    }

    [Fact]
    public async Task Ai_suggestions_drop_known_and_repeated_words()
    {
        await _vocabulary.AddAsync(TestData.Draft("deadline"));
        _coach.Suggestions = [TestData.Draft("Deadline"), TestData.Draft("scope"), TestData.Draft("Scope"), TestData.Draft("budget")];

        var drafts = await _vocabulary.SuggestWithAiAsync(Topic.ItManagerInterview, 5);

        Assert.Equal(["scope", "budget"], drafts.Select(d => d.Word));
        Assert.All(drafts, d => Assert.Equal(Topic.ItManagerInterview, d.Topic));
        Assert.Single(await _vocabulary.SearchAsync(null, null));
    }

    [Fact]
    public async Task New_words_are_limited_per_day_and_due_words_come_first()
    {
        await AddWordsAsync(15);
        var first = await _reviews.GetTodayQueueAsync();
        Assert.Equal(ReviewService.NewCardsPerDay, first.Count);

        foreach (var item in first) await _reviews.RateAsync(item.Id, ReviewRating.Good);
        Assert.Empty(await _reviews.GetTodayQueueAsync());

        _clock.Now = _clock.Now.AddDays(1);
        var next = await _reviews.GetTodayQueueAsync();
        Assert.Equal(15, next.Count);
        Assert.All(next.Take(10), i => Assert.False(i.Card.IsNew));
        Assert.All(next.Skip(10), i => Assert.True(i.Card.IsNew));
    }

    [Fact]
    public async Task Forgotten_word_stays_in_todays_queue()
    {
        await AddWordsAsync(1);
        var item = Assert.Single(await _reviews.GetTodayQueueAsync());
        await _reviews.RateAsync(item.Id, ReviewRating.Again);
        Assert.Single(await _reviews.GetTodayQueueAsync());
    }

    [Fact]
    public async Task Deleting_a_word_keeps_study_history()
    {
        await AddWordsAsync(1);
        var item = Assert.Single(await _reviews.GetTodayQueueAsync());
        await _reviews.RateAsync(item.Id, ReviewRating.Good);
        await _vocabulary.DeleteAsync(item.Id);

        Assert.Empty(await _vocabulary.SearchAsync(null, null));
        Assert.Single(await _logs.GetStudyDatesAsync());
        await Assert.ThrowsAsync<InputValidationException>(() => _reviews.RateAsync(item.Id, ReviewRating.Good));
    }

    [Fact]
    public async Task Dashboard_reports_progress_and_quiz_accuracy()
    {
        await AddWordsAsync(4);
        var quizzes = new QuizService(new VocabularyRepository(_db), _logs, _clock);
        var questions = await quizzes.StartAsync(null);
        Assert.True(await quizzes.AnswerAsync(questions[0], questions[0].Answer));
        Assert.False(await quizzes.AnswerAsync(questions[1], "something else"));
        await _reviews.RateAsync(questions[0].Item.Id, ReviewRating.Good);

        var summary = await new DashboardService(new VocabularyRepository(_db), _logs, _reviews, _clock).GetAsync();

        Assert.Equal((1, 3, 4, 50), (summary.StreakDays, summary.CardsToday, summary.TotalWords, summary.QuizAccuracyPercent));
        Assert.Equal(3, summary.LastSevenDays[^1].Count);
        Assert.Equal(1, summary.Topics.Single(t => t.Topic == Topic.OfficeEnglish).Started);
    }

    [Fact]
    public async Task Writing_review_is_saved_with_a_bounded_score()
    {
        var service = new WritingService(new WritingRepository(_db), _coach, _clock);
        _coach.Feedback = new(140, "I went home.", "Khá tốt.",
            [new() { Original = "I go", Corrected = "I went", ExplanationVi = "Quá khứ" }]);

        await service.ReviewAsync("I go home yesterday.");

        var saved = Assert.Single(await service.GetRecentAsync());
        Assert.Equal(100, saved.Score);
        Assert.Equal("I went", Assert.Single(saved.Corrections).Corrected);
        await Assert.ThrowsAsync<InputValidationException>(() => service.ReviewAsync("  "));
        await Assert.ThrowsAsync<InputValidationException>(() => service.ReviewAsync(new string('a', WritingService.MaxLength + 1)));
    }

    [Fact]
    public async Task Conversation_turns_are_stored_in_order_with_feedback()
    {
        var service = new ConversationService(new ConversationRepository(_db), _coach, _clock);
        var id = (await service.StartAsync("standup")).Id;
        await service.SendAsync(id, " I fix it yesterday. ");
        await service.SendAsync(id, "Then I tested it.");

        var session = await service.GetAsync(id);
        Assert.Equal([MessageRole.Coach, MessageRole.Learner, MessageRole.Coach, MessageRole.Learner, MessageRole.Coach],
            session!.Messages.Select(m => m.Role));
        Assert.Equal(("I fix it yesterday.", "I fixed it."), (session.Messages[1].Text, session.Messages[1].BetterVersion));
        Assert.Equal(3, _coach.LastHistory.Count);
        Assert.Single(await service.GetRecentAsync());
    }

    [Fact]
    public async Task Failed_ai_reply_stores_nothing()
    {
        var service = new ConversationService(new ConversationRepository(_db), _coach, _clock);
        var id = (await service.StartAsync("standup")).Id;
        _coach.Fails = true;

        await Assert.ThrowsAsync<AiUnavailableException>(() => service.SendAsync(id, "Hello"));

        Assert.Single((await service.GetAsync(id))!.Messages);
        Assert.Empty(await _logs.GetStudyDatesAsync());
        await Assert.ThrowsAsync<InputValidationException>(() => service.StartAsync("unknown"));
    }
}
