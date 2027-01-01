using FinalQ.Domain.Enums;
using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class StudentProfile : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid? CountryId { get; set; }
    public Guid? UniversityId { get; set; }
    public Guid? FacultyId { get; set; }
    public Guid? DepartmentId { get; set; }
    public bool IsIndependent { get; set; }
    public int? AcademicYear { get; set; }
    public int? Semester { get; set; }
    public string? Program { get; set; }
    public StudyGoals Goals { get; set; }
    public string UiLanguage { get; set; } = "ar";
    public string ExplanationLanguage { get; set; } = "ar";
    public string QuestionLanguage { get; set; } = "en";
    public Difficulty Difficulty { get; set; } = Difficulty.Mixed;
    public ThemeMode Theme { get; set; } = ThemeMode.System;
    public int SessionMinutes { get; set; } = 25;
    public DateTime? OnboardingCompletedAt { get; set; }
}
