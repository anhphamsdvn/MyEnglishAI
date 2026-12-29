using MyEnglishAI.Application.Common;
using MyEnglishAI.Application.Dashboard;
using MyEnglishAI.Application.Quizzes;

namespace MyEnglishAI.Tests;

public class QuizGeneratorTests
{
    [Fact]
    public void Choices_are_distinct_and_include_the_answer()
    {
        var questions = QuizGenerator.Generate(TestData.Items(12), 10, new Random(1));

        Assert.Equal(10, questions.Count);
        Assert.Equal(10, questions.Select(q => q.Item.Word).Distinct().Count());
        foreach (var q in questions.Where(q => q.Kind != QuestionKind.TypeWord))
        {
            Assert.Equal(QuizGenerator.ChoiceCount, q.Choices.Distinct().Count());
            Assert.Contains(q.Answer, q.Choices);
            Assert.Single(q.Choices, c => q.IsCorrect(c));
        }
    }

    [Fact]
    public void Words_sharing_a_meaning_are_never_offered_together()
    {
        var items = TestData.Items(4);
        items.Add(TestData.Draft("synonym", items[0].MeaningVi).ToItem(new TestClock()));
        for (var seed = 0; seed < 50; seed++)
        {
            foreach (var q in QuizGenerator.Generate(items, 5, new Random(seed)).Where(q => q.Kind == QuestionKind.ChooseWord))
                Assert.Single(q.Choices, c => items.Single(i => i.Word == c).MeaningVi == q.Prompt);
        }
    }

    [Fact]
    public void Too_few_words_is_rejected() =>
        Assert.Throws<InputValidationException>(() => QuizGenerator.Generate(TestData.Items(3), 10, new Random(1)));

    [Theory]
    [InlineData("  Catch   UP ", true)]
    [InlineData("catchup", false)]
    [InlineData(null, false)]
    public void Typed_answers_ignore_case_and_extra_spaces(string? response, bool expected)
    {
        var item = TestData.Draft("catch up").ToItem(new TestClock());
        Assert.Equal(expected, new QuizQuestion(item, QuestionKind.TypeWord, []).IsCorrect(response));
    }
}

public class StreakTests
{
    private static readonly DateOnly Today = new(2026, 3, 1);

    [Theory]
    [InlineData(new int[0], 0)]
    [InlineData(new[] { 0 }, 1)]
    [InlineData(new[] { 0, -1, -2 }, 3)]
    [InlineData(new[] { -1, -2 }, 2)]
    [InlineData(new[] { -2, -3 }, 0)]
    [InlineData(new[] { 0, -2 }, 1)]
    public void Counts_consecutive_days(int[] offsets, int expected) =>
        Assert.Equal(expected, DashboardService.CalculateStreak(offsets.Select(Today.AddDays), Today));
}
