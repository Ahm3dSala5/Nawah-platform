using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using FinalQ.API.Extensions;
using FinalQ.Application.Academic;

namespace FinalQ.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class CatalogController(CatalogService catalog) : ControllerBase
{
    [HttpGet("countries")]
    public Task<List<LookupDto>> Countries(CancellationToken ct) =>
        catalog.CountriesAsync(ct);

    [HttpGet("countries/{id:guid}/universities")]
    public Task<List<LookupDto>> Universities(Guid id, string? search, CancellationToken ct) =>
        catalog.UniversitiesAsync(id, search, ct);

    // Anonymous: the registration form needs both lists before an account exists.
    [AllowAnonymous]
    [HttpGet("universities")]
    public Task<List<UniversityDto>> EgyptianUniversities(CancellationToken ct) =>
        catalog.EgyptianUniversitiesAsync(ct);

    [AllowAnonymous]
    [HttpGet("universities/{id:guid}/faculties")]
    public Task<List<FacultyDto>> Faculties(Guid id, CancellationToken ct) =>
        catalog.FacultiesAsync(id, ct);

    [HttpGet("faculties/{id:guid}/departments")]
    public Task<List<LookupDto>> Departments(Guid id, CancellationToken ct) =>
        catalog.DepartmentsAsync(id, ct);

    [HttpPost("university-requests")]
    public Task<Guid> RequestUniversity(UniversityRequest r, CancellationToken ct) =>
        catalog.AddUniversityAsync(r, User.Id(), approved: false, ct);

    [Authorize(Roles = "admin")]
    [HttpPost("admin/universities")]
    public Task<Guid> AddUniversity(UniversityRequest r, CancellationToken ct) =>
        catalog.AddUniversityAsync(r, User.Id(), approved: true, ct);

    [Authorize(Roles = "admin")]
    [HttpPost("admin/universities/{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        await catalog.ApproveUniversityAsync(id, ct);
        return NoContent();
    }

    [Authorize(Roles = "admin")]
    [HttpPost("admin/faculties")]
    public Task<Guid> AddFaculty(FacultyRequest r, CancellationToken ct) =>
        catalog.AddFacultyAsync(r, ct);

    [Authorize(Roles = "admin")]
    [HttpPost("admin/departments")]
    public Task<Guid> AddDepartment(DepartmentRequest r, CancellationToken ct) =>
        catalog.AddDepartmentAsync(r, ct);
}
