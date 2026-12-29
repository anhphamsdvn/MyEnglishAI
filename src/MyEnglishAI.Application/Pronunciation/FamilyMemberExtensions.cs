using MyEnglishAI.Application.Vocabulary;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Pronunciation;

internal static class FamilyMemberExtensions
{
    public static VocabularyDraft ToDraft(this FamilyMember member, Topic topic) => new()
    {
        Word = member.Word,
        PartOfSpeech = member.PartOfSpeech,
        Ipa = member.Ipa,
        MeaningVi = member.MeaningVi,
        PronunciationHintVi = member.PronunciationHintVi,
        Topic = topic,
        Examples = [member.Example],
    };
}
