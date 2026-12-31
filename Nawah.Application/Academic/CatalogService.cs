using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Nawah.Application.Abstractions;
using Nawah.Application.Common;
using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Academic;

public record LookupDto(Guid Id, string NameAr, string NameEn);
public record FacultyDto(Guid Id, string NameAr, string NameEn, Discipline Discipline);

public record UniversityRequest(
    Guid CountryId,
    [Required, StringLength(200)] string NameAr,
    [Required, StringLength(200)] string NameEn);

public record FacultyRequest(
    Guid UniversityId,
    [Required, StringLength(200)] string NameAr,
    [Required, StringLength(200)] string NameEn,
    Discipline Discipline);

public record DepartmentRequest(
    Guid FacultyId,
    [Required, StringLength(200)] string NameAr,
    [Required, StringLength(200)] string NameEn);

public class CatalogService(IUnitOfWork uow)
{
    public Task<List<LookupDto>> CountriesAsync(CancellationToken ct) =>
        uow.Repository<Country>().Query().OrderBy(c => c.NameEn)
            .Select(c => new LookupDto(c.Id, c.NameAr, c.NameEn)).ToListAsync(ct);

    public Task<List<LookupDto>> UniversitiesAsync(Guid countryId, string? search, CancellationToken ct)
    {
        var query = uow.Repository<University>().Query().Where(u => u.CountryId == countryId && u.IsApproved);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(u => u.NameAr.Contains(search) || u.NameEn.Contains(search));
        return query.OrderBy(u => u.NameEn).Take(50)
            .Select(u => new LookupDto(u.Id, u.NameAr, u.NameEn)).ToListAsync(ct);
    }

    public Task<List<FacultyDto>> FacultiesAsync(Guid universityId, CancellationToken ct) =>
        uow.Repository<Faculty>().Query().Where(f => f.UniversityId == universityId).OrderBy(f => f.NameEn)
            .Select(f => new FacultyDto(f.Id, f.NameAr, f.NameEn, f.Discipline)).ToListAsync(ct);

    public Task<List<LookupDto>> DepartmentsAsync(Guid facultyId, CancellationToken ct) =>
        uow.Repository<Department>().Query().Where(d => d.FacultyId == facultyId).OrderBy(d => d.NameEn)
            .Select(d => new LookupDto(d.Id, d.NameAr, d.NameEn)).ToListAsync(ct);

    // Students' requests stay hidden until an admin approves them.
    public async Task<Guid> AddUniversityAsync(UniversityRequest r, Guid userId, bool approved, CancellationToken ct)
    {
        if (await uow.Repository<Country>().GetByIdAsync(r.CountryId, ct) is null)
            throw AppException.NotFound("Country");
        var university = new University
        {
            CountryId = r.CountryId, NameAr = r.NameAr.Trim(), NameEn = r.NameEn.Trim(),
            IsApproved = approved, RequestedByUserId = userId
        };
        await uow.Repository<University>().AddAsync(university, ct);
        await uow.SaveChangesAsync(ct);
        return university.Id;
    }

    public async Task ApproveUniversityAsync(Guid id, CancellationToken ct)
    {
        var university = await uow.Repository<University>().GetByIdAsync(id, ct)
            ?? throw AppException.NotFound("University");
        university.IsApproved = true;
        await uow.SaveChangesAsync(ct);
    }

    public async Task<Guid> AddFacultyAsync(FacultyRequest r, CancellationToken ct)
    {
        if (await uow.Repository<University>().GetByIdAsync(r.UniversityId, ct) is null)
            throw AppException.NotFound("University");
        var faculty = new Faculty
        {
            UniversityId = r.UniversityId, NameAr = r.NameAr.Trim(), NameEn = r.NameEn.Trim(),
            Discipline = r.Discipline
        };
        await uow.Repository<Faculty>().AddAsync(faculty, ct);
        await uow.SaveChangesAsync(ct);
        return faculty.Id;
    }

    public async Task<Guid> AddDepartmentAsync(DepartmentRequest r, CancellationToken ct)
    {
        if (await uow.Repository<Faculty>().GetByIdAsync(r.FacultyId, ct) is null)
            throw AppException.NotFound("Faculty");
        var department = new Department
        {
            FacultyId = r.FacultyId, NameAr = r.NameAr.Trim(), NameEn = r.NameEn.Trim()
        };
        await uow.Repository<Department>().AddAsync(department, ct);
        await uow.SaveChangesAsync(ct);
        return department.Id;
    }
}
