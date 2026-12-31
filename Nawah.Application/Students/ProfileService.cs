using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Nawah.Application.Abstractions;
using Nawah.Application.Common;
using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Students;

// Every field is optional so onboarding steps can be skipped and completed later.
public record UpdateProfileRequest(
    Guid? CountryId, Guid? UniversityId, Guid? FacultyId, Guid? DepartmentId,
    bool? IsIndependent,
    [Range(1, 10)] int? AcademicYear,
    [Range(1, 4)] int? Semester,
    [StringLength(100)] string? Program,
    StudyGoals? Goals,
    [RegularExpression("ar|en")] string? UiLanguage,
    [RegularExpression("ar|en|mixed")] string? ExplanationLanguage,
    [RegularExpression("ar|en")] string? QuestionLanguage,
    Difficulty? Difficulty,
    ThemeMode? Theme,
    [Range(5, 180)] int? SessionMinutes,
    bool? CompleteOnboarding);

public class ProfileService(IUnitOfWork uow)
{
    public async Task<StudentProfile> GetAsync(Guid userId, CancellationToken ct) =>
        await uow.Repository<StudentProfile>().Query().FirstOrDefaultAsync(p => p.UserId == userId, ct)
            ?? throw AppException.NotFound("Profile");

    public async Task<StudentProfile> UpdateAsync(Guid userId, UpdateProfileRequest r, CancellationToken ct)
    {
        var p = await GetAsync(userId, ct);

        // Changing a parent level clears the levels below it.
        if (r.CountryId is { } country && country != p.CountryId)
        {
            if (await uow.Repository<Country>().GetByIdAsync(country, ct) is null)
                throw AppException.NotFound("Country");
            (p.CountryId, p.UniversityId, p.FacultyId, p.DepartmentId) = (country, null, null, null);
        }
        if (r.IsIndependent == true)
        {
            (p.UniversityId, p.FacultyId, p.DepartmentId) = (null, null, null);
            p.IsIndependent = true;
        }
        else
        {
            if (r.UniversityId is { } university && university != p.UniversityId)
            {
                if (!await uow.Repository<University>().Query()
                        .AnyAsync(u => u.Id == university && u.CountryId == p.CountryId && u.IsApproved, ct))
                    throw AppException.Invalid("University does not belong to the selected country.");
                (p.UniversityId, p.FacultyId, p.DepartmentId) = (university, null, null);
                p.IsIndependent = false;
            }
            if (r.FacultyId is { } faculty && faculty != p.FacultyId)
            {
                if (!await uow.Repository<Faculty>().Query()
                        .AnyAsync(f => f.Id == faculty && f.UniversityId == p.UniversityId, ct))
                    throw AppException.Invalid("Faculty does not belong to the selected university.");
                (p.FacultyId, p.DepartmentId) = (faculty, null);
            }
            if (r.DepartmentId is { } department)
            {
                if (!await uow.Repository<Department>().Query()
                        .AnyAsync(d => d.Id == department && d.FacultyId == p.FacultyId, ct))
                    throw AppException.Invalid("Department does not belong to the selected faculty.");
                p.DepartmentId = department;
            }
        }

        p.AcademicYear = r.AcademicYear ?? p.AcademicYear;
        p.Semester = r.Semester ?? p.Semester;
        p.Program = r.Program ?? p.Program;
        p.Goals = r.Goals ?? p.Goals;
        p.UiLanguage = r.UiLanguage ?? p.UiLanguage;
        p.ExplanationLanguage = r.ExplanationLanguage ?? p.ExplanationLanguage;
        p.QuestionLanguage = r.QuestionLanguage ?? p.QuestionLanguage;
        p.Difficulty = r.Difficulty ?? p.Difficulty;
        p.Theme = r.Theme ?? p.Theme;
        p.SessionMinutes = r.SessionMinutes ?? p.SessionMinutes;
        if (r.CompleteOnboarding == true) p.OnboardingCompletedAt ??= DateTime.UtcNow;

        await uow.SaveChangesAsync(ct);
        return p;
    }
}
