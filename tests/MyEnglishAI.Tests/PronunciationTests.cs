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
    private readonly WordPartService _parts;
    private readonly DrillService _drills;

    public PronunciationTests()
    {
        var words = new VocabularyRepository(_db);
        _repository = new(_db);
        _logs = new(_db);
        _vocabulary = new(words, new FakeCoach(), _clock);
        _spelling = new(_repository, _logs, _clock);
        _families = new(_repository, words, _vocabulary);
        _parts = new(_repository, words, _vocabulary);
        _drills = new(_repository, _logs, _clock);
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

    [Fact]
    public async Task Built_in_word_parts_and_drills_are_complete_and_loaded_once()
    {
        await new DatabaseInitializer(_db, _clock).InitializeAsync();

        var parts = (await _parts.SearchAsync(null)).Parts;
        Assert.Equal(15, parts.Count);
        Assert.All(parts, p => Assert.True(p.Words.Count >= 4, p.Part));
        Assert.All(parts.SelectMany(p => p.Words), w => Assert.False(string.IsNullOrWhiteSpace(w.Breakdown), w.Word));

        var drills = await _drills.GetDrillsAsync();
        Assert.Equal(12, drills.Count(d => d.Kind == DrillKind.Sentence));
        Assert.Equal(13, drills.Count(d => d.Kind == DrillKind.Sound));
        Assert.Equal(10, drills.Count(d => d.Kind == DrillKind.Passage));
        Assert.Empty(Assert.Single(drills, d => d.Kind == DrillKind.Custom).Sentences);
        Assert.All(drills, d => Assert.Equal(d.Kind == DrillKind.Sound, d.GuideVi is not null));
        Assert.Equal(150, drills.Where(d => d.Kind is DrillKind.Sentence or DrillKind.Sound).Sum(d => d.Sentences.Count));
        Assert.All(drills.Where(d => d.Kind == DrillKind.Passage), d => Assert.InRange(d.Sentences.Count, 5, 7));
        Assert.All(drills.SelectMany(d => d.Sentences), s => Assert.True(s.Marked.Count(c => c == '*') % 2 == 0, s.Marked));
    }

    [Theory]
    [InlineData("inter")]
    [InlineData("internship")]
    [InlineData("phỏng vấn")]
    public async Task Word_part_is_found_by_part_word_or_meaning(string search) =>
        Assert.Contains((await _parts.SearchAsync(search)).Parts, p => p.Part == "inter-");

    [Fact]
    public async Task Every_word_part_word_can_be_added_once()
    {
        foreach (var part in (await _parts.SearchAsync(null)).Parts)
            foreach (var word in part.Words)
                if (!(await _parts.SearchAsync(null)).IsKnown(word.Word))
                    await _parts.AddToVocabularyAsync(part.Id, word.Word);

        var inter = (await _parts.SearchAsync("inter-")).Parts.First(p => p.Part == "inter-");
        await Assert.ThrowsAsync<InputValidationException>(() => _parts.AddToVocabularyAsync(inter.Id, "internet"));
        await Assert.ThrowsAsync<InputValidationException>(() => _parts.AddToVocabularyAsync(inter.Id, "banana"));
    }

    [Fact]
    public async Task Drill_sentence_is_cut_into_stressed_pieces()
    {
        var line = (await _drills.GetSentencesAsync((await _drills.GetDrillsAsync())[0].Id)).Lines[0];

        Assert.Equal("Nice to meet you.", line.English);
        Assert.Equal([("Nice", true), (" to ", false), ("meet", true), (" you.", false)], line.Pieces);
    }

    [Fact]
    public async Task Word_part_drill_reads_each_word_then_its_example()
    {
        var part = (await _parts.SearchAsync("inter-")).Parts.First(p => p.Part == "inter-");
        var session = await _drills.GetWordPartAsync(part.Id);

        Assert.Equal(part.Words.Count * 2, session.Lines.Count);
        Assert.Equal(["international", part.Words[0].Example.English], session.Lines.Take(2).Select(l => l.English));
    }

    [Fact]
    public async Task Finished_drill_is_logged_and_unknown_drills_are_rejected()
    {
        var drill = (await _drills.GetDrillsAsync())[0];
        await _drills.CompleteAsync(drill.Id);
        await _drills.CompleteAsync(drill.Id);
        await _drills.CompleteAsync(null);

        var logs = await _logs.GetSinceAsync(_clock.Today());
        Assert.Equal(3, logs.Count);
        Assert.All(logs, l => Assert.Equal(StudyActivity.Speaking, l.Activity));
        var drills = await _drills.GetDrillsAsync();
        Assert.Equal((2, _clock.Today()), (drills[0].CompletedCount, drills[0].LastCompletedOn));
        Assert.All(drills.Skip(1), d => Assert.Equal(0, d.CompletedCount));

        await Assert.ThrowsAsync<InputValidationException>(() => _drills.CompleteAsync(9999));
        await Assert.ThrowsAsync<InputValidationException>(() => _drills.GetSentencesAsync(9999));
        await Assert.ThrowsAsync<InputValidationException>(() => _drills.GetWordPartAsync(9999));
    }

    [Fact]
    public async Task Reflex_shuffles_one_drill_or_mixes_all_but_passages()
    {
        var drills = await _drills.GetDrillsAsync();
        var one = await _drills.GetReflexAsync(drills[0].Id);
        Assert.Equal(
            (await _drills.GetSentencesAsync(drills[0].Id)).Lines.Select(l => l.English).Order(),
            one.Lines.Select(l => l.English).Order());

        var passages = drills.Where(d => d.Kind == DrillKind.Passage)
            .SelectMany(d => d.Sentences).Select(s => s.Marked.Replace("*", "")).ToHashSet();
        var mixed = await _drills.GetReflexAsync(null);
        Assert.Null(mixed.DrillId);
        Assert.Equal(DrillService.MixedReflexCount, mixed.Lines.Count);
        Assert.DoesNotContain(mixed.Lines, l => passages.Contains(l.English));
    }

    [Fact]
    public async Task Own_sentences_can_be_added_practised_and_deleted()
    {
        var id = (await _drills.GetCustomAsync()).Id;
        await Assert.ThrowsAsync<InputValidationException>(() => _drills.GetSentencesAsync(id));

        await _drills.AddCustomSentenceAsync(" The *VPN* is down. ", "VPN bị ngắt.");
        await _drills.AddCustomSentenceAsync("Call me later.", "Gọi tôi sau nhé.");
        await _drills.CompleteAsync(id);

        Assert.Equal(["The VPN is down.", "Call me later."], (await _drills.GetSentencesAsync(id)).Lines.Select(l => l.English));
        await _drills.DeleteCustomSentenceAsync("The *VPN* is down.");
        var custom = await _drills.GetCustomAsync();
        Assert.Equal("Call me later.", Assert.Single(custom.Sentences).Marked);
        Assert.Equal(1, custom.CompletedCount);
    }

    [Theory]
    [InlineData("", "nghĩa")]
    [InlineData("Hello.", " ")]
    [InlineData("*Hello.", "lẻ dấu sao")]
    [InlineData("**", "không có chữ")]
    [InlineData("call ME *later*.", "trùng câu đã có")]
    public async Task Invalid_own_sentence_is_rejected(string english, string vietnamese)
    {
        await _drills.AddCustomSentenceAsync("Call me later.", "Gọi tôi sau nhé.");
        await Assert.ThrowsAsync<InputValidationException>(() => _drills.AddCustomSentenceAsync(english, vietnamese));
        Assert.Single((await _drills.GetCustomAsync()).Sentences);
    }
}
