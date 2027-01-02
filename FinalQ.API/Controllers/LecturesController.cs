using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using FinalQ.API.Extensions;
using FinalQ.Application.Lectures;
using FinalQ.Domain.Entities;

namespace FinalQ.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class LecturesController(LectureService lectures) : ControllerBase
{
    [HttpGet("lectures")]
    public Task<List<LectureDto>> List(Guid? folderId, string? search, bool favorites, bool archived,
        CancellationToken ct) =>
        lectures.ListAsync(User.Id(), folderId, search, favorites, archived, ct);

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

    [HttpGet("lectures/{id:guid}/preview")]
    public async Task<IActionResult> Preview(Guid id, CancellationToken ct)
    {
        var file = await lectures.PreviewAsync(User.Id(), id, ct);
        return File(file.Content, file.ContentType);
    }

    [HttpGet("lectures/{id:guid}/slides")]
    public Task<List<SlideDto>> Slides(Guid id, CancellationToken ct, int page = 1, int pageSize = 20) =>
        lectures.SlidesAsync(User.Id(), id, page, pageSize, ct);

    [HttpPut("slides/{id:guid}/highlight")]
    public async Task<IActionResult> Highlight(Guid id, HighlightRequest r, CancellationToken ct)
    {
        await lectures.HighlightAsync(User.Id(), id, r, ct);
        return NoContent();
    }

    [HttpGet("lectures/{id:guid}/documents")]
    public Task<List<StudyDocument>> Documents(Guid id, CancellationToken ct) =>
        lectures.DocumentsAsync(User.Id(), id, ct);
}
