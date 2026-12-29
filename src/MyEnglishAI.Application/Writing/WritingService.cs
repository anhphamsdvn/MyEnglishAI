using MyEnglishAI.Application.Abstractions;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Writing;

public class WritingService(IWritingRepository repository, IEnglishCoach coach, TimeProvider time)
{
    public const int MaxLength = 3000;

    public async Task<WritingSubmission> ReviewAsync(string? text, CancellationToken ct = default)
    {
        var original = Guard.RequiredText(text, "bài viết", MaxLength);
        var feedback = await coach.ReviewWritingAsync(original, ct);
        var submission = new WritingSubmission
        {
            OriginalText = original,
            CorrectedText = feedback.CorrectedText,
            Score = Math.Clamp(feedback.Score, 0, 100),
            SummaryVi = feedback.SummaryVi,
            Corrections = [.. feedback.Corrections],
            CreatedAtUtc = time.UtcDateTime(),
        };
        await repository.AddAsync(submission, new StudyLog { Date = time.Today(), Activity = StudyActivity.Writing }, ct);
        return submission;
    }

    public Task<IReadOnlyList<WritingSubmission>> GetRecentAsync(CancellationToken ct = default) =>
        repository.GetRecentAsync(10, ct);
}
