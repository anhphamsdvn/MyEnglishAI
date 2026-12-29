using MyEnglishAI.Application.Common;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Quizzes;

public enum QuestionKind
{
    ChooseMeaning = 0,
    ChooseWord = 1,
    TypeWord = 2,
}

public record QuizQuestion(VocabularyItem Item, QuestionKind Kind, IReadOnlyList<string> Choices)
{
    public string Prompt => Kind == QuestionKind.ChooseMeaning ? Item.Word : Item.MeaningVi;
    public string Answer => Kind == QuestionKind.ChooseMeaning ? Item.MeaningVi : Item.Word;

    public bool IsCorrect(string? response) =>
        response is not null && VocabularyItem.Normalize(response) == VocabularyItem.Normalize(Answer);
}

public static class QuizGenerator
{
    public const int ChoiceCount = 4;

    public static IReadOnlyList<QuizQuestion> Generate(IReadOnlyList<VocabularyItem> items, int count, Random random)
    {
        // Two words can share a meaning; as choices they would make a question ambiguous.
        if (items.DistinctBy(i => i.MeaningVi).Count() < ChoiceCount)
            throw new InputValidationException($"Cần ít nhất {ChoiceCount} từ có nghĩa khác nhau để tạo bài kiểm tra.");

        var shuffled = items.ToArray();
        random.Shuffle(shuffled);
        return shuffled.Take(count).Select((item, i) => Create(item, (QuestionKind)(i % 3), items, random)).ToList();
    }

    private static QuizQuestion Create(VocabularyItem item, QuestionKind kind, IReadOnlyList<VocabularyItem> items, Random random)
    {
        switch (kind)
        {
            case QuestionKind.ChooseMeaning:
                return new(item, kind, Choices(item, items, i => i.MeaningVi, random));
            case QuestionKind.ChooseWord:
                return new(item, kind, Choices(item, items, i => i.Word, random));
            default:
                return new(item, kind, []);
        }
    }

    private static string[] Choices(
        VocabularyItem item, IReadOnlyList<VocabularyItem> items, Func<VocabularyItem, string> select, Random random)
    {
        var others = items.Where(i => i.MeaningVi != item.MeaningVi).DistinctBy(i => i.MeaningVi).ToArray();
        random.Shuffle(others);
        string[] choices = [select(item), .. others.Take(ChoiceCount - 1).Select(select)];
        random.Shuffle(choices);
        return choices;
    }
}
