using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nawah.Application.Courses;
using Nawah.Domain.Entities;

namespace Nawah.API.Controllers;

[ApiController]
[Authorize]
[Route("api/courses")]
public class CoursesController(CourseService courses) : ControllerBase
{
    [HttpGet]
    public Task<List<Course>> List(CancellationToken ct) => courses.ListAsync(User.Id(), ct);

    [HttpPost]
    public Task<Course> Create(CourseRequest r, CancellationToken ct) => courses.CreateAsync(User.Id(), r, ct);

    [HttpPut("{id:guid}")]
    public Task<Course> Update(Guid id, CourseRequest r, CancellationToken ct) =>
        courses.UpdateAsync(User.Id(), id, r, ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await courses.DeleteAsync(User.Id(), id, ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/materials")]
    public Task<List<MaterialDto>> Materials(Guid id, CancellationToken ct) =>
        courses.MaterialsAsync(User.Id(), id, ct);

    [HttpPost("{id:guid}/materials")]
    [RequestSizeLimit(CourseService.MaxFileBytes + 1024 * 1024)]
    public async Task<MaterialDto> Upload(Guid id, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return await courses.UploadAsync(User.Id(), id, file.FileName, file.Length, stream, ct);
    }

    [HttpGet("/api/materials/{id:guid}/file")]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var file = await courses.DownloadAsync(User.Id(), id, ct);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpDelete("/api/materials/{id:guid}")]
    public async Task<IActionResult> DeleteMaterial(Guid id, CancellationToken ct)
    {
        await courses.DeleteMaterialAsync(User.Id(), id, ct);
        return NoContent();
    }
}
