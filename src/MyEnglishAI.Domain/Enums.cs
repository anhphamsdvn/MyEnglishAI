namespace MyEnglishAI.Domain;

public enum Topic
{
    DailyCommunication = 0,
    OfficeEnglish = 1,
    ItManagerInterview = 2,
}

/// <summary>How well the learner recalled a card.</summary>
public enum ReviewRating
{
    Again = 0,
    Hard = 1,
    Good = 2,
    Easy = 3,
}

public enum StudyActivity
{
    Review = 0,
    Quiz = 1,
    Writing = 2,
    Conversation = 3,
    Spelling = 4,
    Speaking = 5,
}

public enum MessageRole
{
    Learner = 0,
    Coach = 1,
}
