using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Students;

// Every field is optional so onboarding steps can be skipped and completed later.
public record UpdateProfileRequest(
    Guid? CountryId, Guid? UniversityId, Guid? FacultyId, Guid? DepartmentId,
    bool? IsIndependent,
    int? AcademicYear,
    int? Semester,
    string? Program,
    StudyGoals? Goals,
    string? UiLanguage,
    string? ExplanationLanguage,
    string? QuestionLanguage,
    Difficulty? Difficulty,
    ThemeMode? Theme,
    int? SessionMinutes,
    bool? CompleteOnboarding);
