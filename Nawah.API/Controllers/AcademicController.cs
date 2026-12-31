using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nawah.Application.Academic;
using Nawah.Application.Students;
using Nawah.Domain.Entities;

namespace Nawah.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class AcademicController(CatalogService catalog, ProfileService profiles) : ControllerBase
{
    [HttpGet("countries")]
    public Task<List<LookupDto>> Countries(CancellationToken ct) => catalog.CountriesAsync(ct);

    [HttpGet("countries/{id:guid}/universities")]
    public Task<List<LookupDto>> Universities(Guid id, string? search, CancellationToken ct) =>
        catalog.UniversitiesAsync(id, search, ct);

    [HttpGet("universities/{id:guid}/faculties")]
    public Task<List<FacultyDto>> Faculties(Guid id, CancellationToken ct) => catalog.FacultiesAsync(id, ct);

    [HttpGet("faculties/{id:guid}/departments")]
    public Task<List<LookupDto>> Departments(Guid id, CancellationToken ct) => catalog.DepartmentsAsync(id, ct);

    [HttpPost("university-requests")]
    public Task<Guid> RequestUniversity(UniversityRequest r, CancellationToken ct) =>
        catalog.AddUniversityAsync(r, User.Id(), approved: false, ct);

    [HttpGet("me/profile")]
    public Task<StudentProfile> Profile(CancellationToken ct) => profiles.GetAsync(User.Id(), ct);

    [HttpPatch("me/profile")]
    public Task<StudentProfile> Update(UpdateProfileRequest r, CancellationToken ct) =>
        profiles.UpdateAsync(User.Id(), r, ct);

    [Authorize(Roles = "admin"), HttpPost("admin/universities")]
    public Task<Guid> AddUniversity(UniversityRequest r, CancellationToken ct) =>
        catalog.AddUniversityAsync(r, User.Id(), approved: true, ct);

    [Authorize(Roles = "admin"), HttpPost("admin/universities/{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        await catalog.ApproveUniversityAsync(id, ct);
        return NoContent();
    }

    [Authorize(Roles = "admin"), HttpPost("admin/faculties")]
    public Task<Guid> AddFaculty(FacultyRequest r, CancellationToken ct) => catalog.AddFacultyAsync(r, ct);

    [Authorize(Roles = "admin"), HttpPost("admin/departments")]
    public Task<Guid> AddDepartment(DepartmentRequest r, CancellationToken ct) => catalog.AddDepartmentAsync(r, ct);
}
