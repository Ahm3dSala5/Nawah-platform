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
public class FoldersController(LectureService lectures) : ControllerBase
{
    [HttpGet("folders")]
    public Task<List<Folder>> List(CancellationToken ct) =>
        lectures.FoldersAsync(User.Id(), ct);

    [HttpPost("folders")]
    public Task<Guid> Create(FolderRequest r, CancellationToken ct) =>
        lectures.CreateFolderAsync(User.Id(), r, ct);

    [HttpDelete("folders/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await lectures.DeleteFolderAsync(User.Id(), id, ct);
        return NoContent();
    }
}
