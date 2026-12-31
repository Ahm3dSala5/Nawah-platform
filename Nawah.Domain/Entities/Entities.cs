using Nawah.Domain.Enums;

namespace Nawah.Domain.Entities;

public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public class User : BaseEntity
{
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public string PasswordHash { get; set; } = "";
    public DateTime? EmailConfirmedAt { get; set; }
    public bool IsAdmin { get; set; }
    public int FailedLoginCount { get; set; }
    public DateTime? LockedUntil { get; set; }
}

public class RefreshToken : BaseEntity
{
    public Guid UserId { get; set; }
    public required string TokenHash { get; set; }
    public string? DeviceName { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
}

public class UserToken : BaseEntity
{
    public Guid UserId { get; set; }
    public UserTokenPurpose Purpose { get; set; }
    public required string TokenHash { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
}

public class Country : BaseEntity
{
    public required string Code { get; set; }
    public required string NameAr { get; set; }
    public required string NameEn { get; set; }
}

public class University : BaseEntity
{
    public Guid CountryId { get; set; }
    public required string NameAr { get; set; }
    public required string NameEn { get; set; }
    public bool IsApproved { get; set; }
    public Guid? RequestedByUserId { get; set; }
}

public class Faculty : BaseEntity
{
    public Guid UniversityId { get; set; }
    public required string NameAr { get; set; }
    public required string NameEn { get; set; }
    public Discipline Discipline { get; set; }
}

public class Department : BaseEntity
{
    public Guid FacultyId { get; set; }
    public required string NameAr { get; set; }
    public required string NameEn { get; set; }
}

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

public class Course : BaseEntity
{
    public Guid OwnerId { get; set; }
    public required string Name { get; set; }
    public string? Code { get; set; }
    public int? AcademicYear { get; set; }
    public int? Semester { get; set; }
    public bool IsElective { get; set; }
    public Discipline Discipline { get; set; }
}

public class StudyMaterial : BaseEntity
{
    public Guid OwnerId { get; set; }
    public Guid CourseId { get; set; }
    public required string Title { get; set; }
    public required string FileName { get; set; }
    public required string ContentType { get; set; }
    public long SizeBytes { get; set; }
    public required string StorageKey { get; set; }
    public MaterialStatus Status { get; set; } = MaterialStatus.Uploaded;
}
