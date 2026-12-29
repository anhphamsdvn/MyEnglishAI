using MyEnglishAI.Application.Common;
using MyEnglishAI.Application.Pronunciation;
using MyEnglishAI.Application.Vocabulary;
using MyEnglishAI.Domain;
using MyEnglishAI.Infrastructure.Persistence;

namespace MyEnglishAI.Tests;

public sealed class PronunciationTests : IAsyncLifetime
{
    private readonly TestDatabase _db = new();
    private readonly TestClock _clock = new();
    private readonly PronunciationRepository _repository;
    private readonly StudyLogRepository _logs;
    private readonly VocabularyService _vocabulary;
    private readonly SpellingService _spelling;
    private readonly WordFamilyService _families;

    public PronunciationTests()
    {
        var words = new VocabularyRepository(_db);
        _repository = new(_db);
        _logs = new(_db);
        _vocabulary = new(words, new FakeCoach(), _clock);
        _spelling = new(_repository, _logs, _clock);
        _families = new(_repository, words, _vocabulary);
    }

    public Task InitializeAsync() => new DatabaseInitializer(_db, _clock).InitializeAsync();

    public Task DisposeAsync()
    {
        _db.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public void Word_is_split_into_sounds_with_silent_letters()
    {
        var word = new SpellingWord { Parts = "s-t-a-tion-e", Sounds = "ˈs-t-eɪ-ʃən-_", MeaningVi = "x" };

        Assert.Equal("statione", word.Word);
        Assert.Equal("/ˈsteɪʃən/", word.Ipa);
        Assert.Equal([("s", "s"), ("t", "t"), ("a", "eɪ"), ("tion", "ʃən"), ("e", null)], word.Split());
    }

    [Fact]
    public async Task Built_in_lessons_are_complete_and_loaded_once()
    {
        await new DatabaseInitializer(_db, _clock).InitializeAsync();

        var letters = await _spelling.GetLettersAsync();
        Assert.Equal("ABCDEFGHIJKLMNOPQRSTUVWXYZ", string.Concat(letters.Select(l => l.Letter)));
        Assert.All(letters, l => Assert.NotEmpty(l.Sounds));

        var patterns = await _spelling.GetPatternsAsync();
        Assert.Equal(36, patterns.Count);
        Assert.All(patterns, p => Assert.True(p.Words.Count >= 3, p.Pattern));
        Assert.All(patterns.SelectMany(p => p.Words),
            w => Assert.Equal(w.Parts.Split('-').Length, w.Sounds.Split('-').Length));

        var families = (await _families.SearchAsync(null)).Families;
        Assert.Equal(16, families.Count);
        Assert.All(families, f => Assert.True(f.Members.Count >= 2 && f.Related.Count >= 2, f.Root));
    }

    [Fact]
    public async Task Practice_stays_on_the_chosen_pattern_and_does_not_repeat_the_word()
    {
        var pattern = (await _spelling.GetPatternsAsync()).First(p => p.Pattern == "sh");
        for (var i = 0; i < 30; i++)
        {
            var exercise = await _spelling.PickAsync(pattern.Id, "ship");
            Assert.Equal(pattern.Id, exercise.Pattern.Id);
            Assert.NotEqual("ship", exercise.Word.Word);
        }
    }

    [Fact]
    public async Task Answer_is_checked_ignoring_case_and_logged()
    {
        var pattern = (await _spelling.GetPatternsAsync()).First(p => p.Pattern == "sh");
        var exercise = await _spelling.GetAsync(pattern.Id, 0);

        Assert.True(await _spelling.AnswerAsync(exercise, " SHIP "));
        Assert.False(await _spelling.AnswerAsync(exercise, "sip"));
        await Assert.ThrowsAsync<InputValidationException>(() => _spelling.AnswerAsync(exercise, " "));

        var logs = await _logs.GetSinceAsync(_clock.Today());
        Assert.Equal([true, false], logs.OrderBy(l => l.Id).Select(l => l.IsCorrect));
        Assert.All(logs, l => Assert.Equal(StudyActivity.Spelling, l.Activity));
    }

    [Theory]
    [InlineData(99999, 0)]
    [InlineData(1, -1)]
    [InlineData(1, 99)]
    public async Task Unknown_exercise_is_rejected(int patternId, int wordIndex) =>
        await Assert.ThrowsAsync<InputValidationException>(() => _spelling.GetAsync(patternId, wordIndex));

    [Theory]
    [InlineData("Manager")]
    [InlineData("supervise")]
    [InlineData("giám sát")]
    public async Task Family_is_found_by_member_related_word_or_meaning(string search) =>
        Assert.Contains((await _families.SearchAsync(search)).Families, f => f.Root == "manage");

    [Fact]
    public async Task Family_word_joins_the_vocabulary_once()
    {
        var before = await _families.SearchAsync("manager");
        var family = before.Families.First(f => f.Root == "manage");
        Assert.False(before.IsKnown("manager"));

        await _families.AddToVocabularyAsync(family.Id, "manager");

        Assert.True((await _families.SearchAsync(null)).IsKnown("manager"));
        var item = Assert.Single(await _vocabulary.SearchAsync("manager", null), i => i.Word == "manager");
        Assert.Equal((Topic.ItManagerInterview, "/ˈmænɪdʒər/", true), (item.Topic, item.Ipa, item.Card.IsNew));
        await Assert.ThrowsAsync<InputValidationException>(() => _families.AddToVocabularyAsync(family.Id, "manager"));
        await Assert.ThrowsAsync<InputValidationException>(() => _families.AddToVocabularyAsync(family.Id, "banana"));
    }

    [Fact]
    public async Task Every_family_word_can_be_added()
    {
        var list = await _families.SearchAsync(null);
        foreach (var family in list.Families)
            foreach (var member in family.Members.Where(m => !list.IsKnown(m.Word)))
                await _families.AddToVocabularyAsync(family.Id, member.Word);
    }
}
