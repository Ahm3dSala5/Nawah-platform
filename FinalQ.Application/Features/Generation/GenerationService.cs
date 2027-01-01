using Microsoft.EntityFrameworkCore;

namespace FinalQ.Application.Generation;

public class GenerationService(IUnitOfWork uow, JobService jobs, UsageService usage)
{
    public async Task<Guid> QuestionsAsync(Guid userId, Guid lectureId, GenerateQuestionsRequest r,
        CancellationToken ct)
    {
        var profile = await ReadyProfileAsync(userId, lectureId, ct);
        await usage.EnsureAsync(userId, UsageMetric.Questions, ct);
        var spec = r with
        {
            Types = r.Types is { Count: > 0 } ? r.Types : [QuestionType.MultipleChoice, QuestionType.TrueFalse],
            Difficulty = r.Difficulty ?? profile?.Difficulty ?? Difficulty.Mixed,
            Language = r.Language ?? profile?.QuestionLanguage ?? "en"
        };
        return await jobs.StartAsync(userId, JobType.Questions, lectureId, spec, ct);
    }

    public async Task<Guid> FlashcardsAsync(Guid userId, Guid lectureId, int count, CancellationToken ct)
    {
        var profile = await ReadyProfileAsync(userId, lectureId, ct);
        var spec = new FlashcardJob(Math.Clamp(count, 1, 50), profile?.ExplanationLanguage is "en" ? "en" : "ar");
        return await jobs.StartAsync(userId, JobType.Flashcards, lectureId, spec, ct);
    }

    public async Task<Guid> DocumentAsync(Guid userId, Guid lectureId, DocumentKind kind, CancellationToken ct)
    {
        if (!Enum.IsDefined(kind)) throw AppException.Invalid("Unknown document kind.");
        var profile = await ReadyProfileAsync(userId, lectureId, ct);
        var spec = new DocumentJob(kind, profile?.ExplanationLanguage ?? "ar");
        return await jobs.StartAsync(userId, JobType.Document, lectureId, spec, ct);
    }

    private async Task<StudentProfile?> ReadyProfileAsync(Guid userId, Guid lectureId, CancellationToken ct)
    {
        var lecture = await uow.GetOwnedAsync<Lecture>(userId, lectureId, ct);
        if (lecture.Status != MaterialStatus.Ready) throw AppException.Conflict("Lecture is still processing.");
        return await uow.Repository<StudentProfile>().Query().FirstOrDefaultAsync(p => p.UserId == userId, ct);
    }
}
