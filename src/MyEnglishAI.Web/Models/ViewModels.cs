using MyEnglishAI.Application.Pronunciation;
using MyEnglishAI.Application.Quizzes;
using MyEnglishAI.Application.Vocabulary;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Web.Models;

public record ReviewViewModel(VocabularyItem? Current, int Remaining);

public record VocabularyIndexViewModel(IReadOnlyList<VocabularyItem> Items, string? Search, Topic? Topic, bool AiEnabled);

/// <summary>A speaker button; Slow adds a second button that reads slowly. Hidden keeps the text out of the label.</summary>
public record SpeakModel(string Text, bool Slow = false, bool Hidden = false);

/// <param name="Only">The pattern being practised, or null when patterns are mixed.</param>
/// <param name="Response">The learner's answer, once given.</param>
public record SpellingExerciseViewModel(SpellingExercise Exercise, int? Only, string? Response)
{
    public bool Answered => Response is not null;
    public bool Correct => Response is not null && Exercise.IsCorrect(Response);
}

public record WordFamilyViewModel(WordFamilyList List, string? Search);

public record WordPartViewModel(WordPartList List, string? Search);

/// <summary>A word with an "add to reviews" button, posted to the current controller's Add action.</summary>
/// <param name="GroupId">The word family or word part that lists the word.</param>
public record FamilyMemberModel(int GroupId, FamilyMember Member, bool Known, string? Search);

/// <summary>One word on the add form. Validation happens in the Application layer.</summary>
public class WordForm
{
    public bool Include { get; set; } = true;
    public Topic Topic { get; set; }
    public string? Word { get; set; }
    public string? PartOfSpeech { get; set; }
    public string? Ipa { get; set; }
    public string? MeaningVi { get; set; }
    public string? PronunciationHintVi { get; set; }
    public string? Collocations { get; set; }
    public List<ExampleForm> Examples { get; set; } = [new()];

    /// <summary>Why saving this word failed; set by the server only.</summary>
    public string? Error { get; internal set; }

    public static WordForm From(VocabularyDraft draft) => new()
    {
        Topic = draft.Topic,
        Word = draft.Word,
        PartOfSpeech = draft.PartOfSpeech,
        Ipa = draft.Ipa,
        MeaningVi = draft.MeaningVi,
        PronunciationHintVi = draft.PronunciationHintVi,
        Collocations = string.Join('\n', draft.Collocations),
        Examples = draft.Examples.Select(e => new ExampleForm { English = e.English, Vietnamese = e.Vietnamese }).ToList(),
    };

    public VocabularyDraft ToDraft() => new()
    {
        Topic = Topic,
        Word = Word ?? "",
        PartOfSpeech = PartOfSpeech ?? "",
        Ipa = Ipa ?? "",
        MeaningVi = MeaningVi ?? "",
        PronunciationHintVi = PronunciationHintVi ?? "",
        Collocations = [.. (Collocations ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)],
        Examples = Examples.Select(e => new ExampleSentence { English = e.English ?? "", Vietnamese = e.Vietnamese ?? "" }).ToList(),
    };
}

public class ExampleForm
{
    public string? English { get; set; }
    public string? Vietnamese { get; set; }
}

/// <summary>A quiz in progress, kept in the session.</summary>
public class QuizState
{
    public List<QuizStep> Steps { get; set; } = [];
    public int Index { get; set; }

    /// <summary>The learner's answer to the current question, once given.</summary>
    public string? Response { get; set; }

    public List<int> WrongIds { get; set; } = [];
}

public record QuizStep(int ItemId, QuestionKind Kind, IReadOnlyList<string> Choices);

public record QuizQuestionViewModel(QuizQuestion Question, int Number, int Total, string? Response)
{
    public bool Answered => Response is not null;
    public bool Correct => Question.IsCorrect(Response);
}

public record QuizResultViewModel(int Total, int Correct, IReadOnlyList<VocabularyItem> Wrong);

public record ConversationViewModel(ConversationSession Session, string? Text = null, string? Error = null);

public record WritingViewModel(
    IReadOnlyList<WritingSubmission> Recent, WritingSubmission? Current = null, string? Text = null, string? Error = null);

/// <summary>The learner's own drill sentences, with the typed text when adding one failed.</summary>
public record OwnSentencesViewModel(SpeakingDrill Drill, string? English, string? Vietnamese, string? Error);
