namespace MyEnglishAI.Domain;

/// <summary>A letter of the alphabet: its name, and the sounds it makes inside words.</summary>
public class AlphabetLetter
{
    public int Id { get; set; }
    public required string Letter { get; set; }
    public required string NameIpa { get; set; }
    public required string NameHintVi { get; set; }
    public required string TipVi { get; set; }
    public List<LetterSound> Sounds { get; set; } = [];
}

public class LetterSound
{
    public required string Ipa { get; set; }
    public required string HintVi { get; set; }
    public required string Word { get; set; }
    public required string WordIpa { get; set; }
    public required string MeaningVi { get; set; }
}

public enum PatternGroup
{
    ShortVowel = 0,
    SilentE = 1,
    VowelTeam = 2,
    RControlled = 3,
    ConsonantDigraph = 4,
    SilentLetter = 5,
    Ending = 6,
}

/// <summary>A rule linking a group of letters to a sound, such as "sh" to /ʃ/.</summary>
public class SpellingPattern
{
    public int Id { get; set; }
    public PatternGroup Group { get; set; }
    public required string Pattern { get; set; }
    public required string Ipa { get; set; }
    public required string HintVi { get; set; }
    public required string RuleVi { get; set; }
    public List<SpellingWord> Words { get; set; } = [];
}

/// <summary>A word split into letter groups and the sound of each one, e.g. "sh-i-p" and "ʃ-ɪ-p".</summary>
public class SpellingWord
{
    private const string Silent = "_";

    public required string Parts { get; set; }

    /// <summary>One sound per part; "_" marks silent letters.</summary>
    public required string Sounds { get; set; }

    public required string MeaningVi { get; set; }

    public string Word => Parts.Replace("-", "");
    public string Ipa => $"/{Sounds.Replace("-", "").Replace(Silent, "")}/";

    /// <summary>Each letter group with its sound; the sound is null when the letters are silent.</summary>
    public IEnumerable<(string Letters, string? Sound)> Split() =>
        Parts.Split('-').Zip(Sounds.Split('-'), (letters, sound) => (letters, sound == Silent ? null : sound.Trim('ˈ')));
}

/// <summary>Words built from one root, plus words close to it in meaning.</summary>
public class WordFamily
{
    public int Id { get; set; }
    public required string Root { get; set; }
    public required string MeaningVi { get; set; }
    public required string NoteVi { get; set; }
    public Topic Topic { get; set; }
    public List<FamilyMember> Members { get; set; } = [];
    public List<RelatedWord> Related { get; set; } = [];
}

public class FamilyMember
{
    public required string Word { get; set; }
    public required string PartOfSpeech { get; set; }
    public required string Ipa { get; set; }
    public required string PronunciationHintVi { get; set; }
    public required string MeaningVi { get; set; }
    public required ExampleSentence Example { get; set; }

    /// <summary>How the word is built, e.g. "inter (giữa) + net (mạng)". Set for words listed under a word part.</summary>
    public string? Breakdown { get; set; }
}

public class RelatedWord
{
    public required string Word { get; set; }

    /// <summary>Vietnamese label such as "đồng nghĩa" or "trái nghĩa".</summary>
    public required string RelationVi { get; set; }

    public required string Ipa { get; set; }
    public required string MeaningVi { get; set; }
}

public enum WordPartKind
{
    Prefix = 0,
    Root = 1,
    Suffix = 2,
}

/// <summary>A prefix, root or suffix, such as "inter-", and words that can be worked out from it.</summary>
public class WordPart
{
    public int Id { get; set; }
    public required string Part { get; set; }
    public WordPartKind Kind { get; set; }
    public required string MeaningVi { get; set; }
    public required string NoteVi { get; set; }
    public Topic Topic { get; set; }
    public List<FamilyMember> Words { get; set; } = [];
}

public enum DrillKind
{
    Sentence = 0,
    Sound = 1,

    /// <summary>A short text to learn by heart.</summary>
    Passage = 2,

    /// <summary>The learner's own sentences. There is exactly one such drill.</summary>
    Custom = 3,
}

/// <summary>Sentences to read aloud repeatedly: slowly, naturally, fast, then in one breath.</summary>
public class SpeakingDrill
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string FocusVi { get; set; }
    public DrillKind Kind { get; set; }

    /// <summary>Mouth position and hand gesture, for sound drills.</summary>
    public string? GuideVi { get; set; }

    public int CompletedCount { get; set; }
    public DateOnly? LastCompletedOn { get; set; }
    public List<DrillSentence> Sentences { get; set; } = [];
}

public class DrillSentence
{
    /// <summary>The sentence with its stressed words between asterisks: "*Nice* to *meet* you."</summary>
    public required string Marked { get; set; }

    public required string Vietnamese { get; set; }
}
