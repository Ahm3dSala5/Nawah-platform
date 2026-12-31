using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Nawah.Application.Abstractions;
using Nawah.Application.Common;
using Nawah.Application.Generation;
using Nawah.Application.Lectures;
using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class LecturesController(LectureService lectures, JobService jobs, IUnitOfWork uow) : ControllerBase
{
    [HttpGet("folders")]
    public Task<List<Folder>> Folders(CancellationToken ct) => lectures.FoldersAsync(User.Id(), ct);

    [HttpPost("folders")]
    public Task<Guid> CreateFolder(FolderRequest r, CancellationToken ct) =>
        lectures.CreateFolderAsync(User.Id(), r, ct);

    [HttpDelete("folders/{id:guid}")]
    public async Task<IActionResult> DeleteFolder(Guid id, CancellationToken ct)
    {
        await lectures.DeleteFolderAsync(User.Id(), id, ct);
        return NoContent();
    }

    [HttpGet("lectures")]
    public Task<List<LectureDto>> List(Guid? folderId, string? search, bool favorites, bool archived,
        CancellationToken ct) => lectures.ListAsync(User.Id(), folderId, search, favorites, archived, ct);

    [HttpPost("lectures")]
    [EnableRateLimiting("ai")]
    [RequestSizeLimit(LectureService.MaxFileBytes + 1024 * 1024)]
    public async Task<UploadResult> Upload(IFormFile file, [FromForm] Guid? folderId, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return await lectures.UploadAsync(User.Id(), folderId, file.FileName, file.Length, stream, ct);
    }

    [HttpPatch("lectures/{id:guid}")]
    public Task<LectureDto> Update(Guid id, UpdateLectureRequest r, CancellationToken ct) =>
        lectures.UpdateAsync(User.Id(), id, r, ct);

    [HttpDelete("lectures/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await lectures.DeleteAsync(User.Id(), id, ct);
        return NoContent();
    }

    [HttpGet("lectures/{id:guid}/file")]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var file = await lectures.DownloadAsync(User.Id(), id, ct);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("lectures/{id:guid}/slides")]
    public Task<List<SlideDto>> Slides(Guid id, CancellationToken ct, int page = 1, int pageSize = 20) =>
        lectures.SlidesAsync(User.Id(), id, page, pageSize, ct);

    [HttpPost("lectures/{id:guid}/questions")]
    [EnableRateLimiting("ai")]
    public async Task<IActionResult> GenerateQuestions(Guid id, GenerateQuestionsRequest r, CancellationToken ct)
    {
        var profile = await ReadyLectureProfileAsync(id, ct);
        var spec = r with
        {
            Types = r.Types is { Count: > 0 } ? r.Types : [QuestionType.MultipleChoice, QuestionType.TrueFalse],
            Difficulty = r.Difficulty ?? profile?.Difficulty ?? Difficulty.Mixed,
            Language = r.Language ?? profile?.QuestionLanguage ?? "en"
        };
        var jobId = await jobs.StartAsync(User.Id(), JobType.Questions, id, spec, ct);
        return Accepted(new { jobId });
    }

    [HttpPost("lectures/{id:guid}/flashcards")]
    [EnableRateLimiting("ai")]
    public async Task<IActionResult> GenerateFlashcards(Guid id, CancellationToken ct, int count = 20)
    {
        var profile = await ReadyLectureProfileAsync(id, ct);
        var spec = new FlashcardJob(Math.Clamp(count, 1, 50), profile?.ExplanationLanguage is "en" ? "en" : "ar");
        return Accepted(new { jobId = await jobs.StartAsync(User.Id(), JobType.Flashcards, id, spec, ct) });
    }

    [HttpPost("lectures/{id:guid}/documents/{kind}")]
    [EnableRateLimiting("ai")]
    public async Task<IActionResult> GenerateDocument(Guid id, DocumentKind kind, CancellationToken ct)
    {
        if (!Enum.IsDefined(kind)) throw AppException.Invalid("Unknown document kind.");
        var profile = await ReadyLectureProfileAsync(id, ct);
        var spec = new DocumentJob(kind, profile?.ExplanationLanguage ?? "ar");
        return Accepted(new { jobId = await jobs.StartAsync(User.Id(), JobType.Document, id, spec, ct) });
    }

    [HttpGet("lectures/{id:guid}/documents")]
    public Task<List<StudyDocument>> Documents(Guid id, CancellationToken ct) =>
        uow.Owned<StudyDocument>(User.Id()).Where(d => d.LectureId == id)
            .OrderByDescending(d => d.CreatedAt).ToListAsync(ct);

    [HttpGet("jobs/{id:guid}")]
    public Task<JobDto> Job(Guid id, CancellationToken ct) => jobs.GetAsync(User.Id(), id, ct);

    private async Task<StudentProfile?> ReadyLectureProfileAsync(Guid lectureId, CancellationToken ct)
    {
        var userId = User.Id();
        var lecture = await uow.GetOwnedAsync<Lecture>(userId, lectureId, ct);
        if (lecture.Status != MaterialStatus.Ready) throw AppException.Conflict("Lecture is still processing.");
        return await uow.Repository<StudentProfile>().Query().FirstOrDefaultAsync(p => p.UserId == userId, ct);
    }
}
