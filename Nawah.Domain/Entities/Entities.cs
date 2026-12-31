using Nawah.Domain.Enums;

namespace Nawah.Domain.Entities;

public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public abstract class OwnedEntity : BaseEntity
{
    public Guid OwnerId { get; set; }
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

public class Folder : OwnedEntity
{
    public Guid? ParentId { get; set; }
    public required string Name { get; set; }
}

public class Lecture : OwnedEntity
{
    public Guid? FolderId { get; set; }
    public required string Title { get; set; }
    public required string FileName { get; set; }
    public required string ContentType { get; set; }
    public long SizeBytes { get; set; }
    public required string StorageKey { get; set; }
    public MaterialStatus Status { get; set; } = MaterialStatus.Uploaded;
    public int SlideCount { get; set; }
    public string Tags { get; set; } = "";
    public bool IsFavorite { get; set; }
    public bool IsArchived { get; set; }
}

public class Slide : OwnedEntity
{
    public Guid LectureId { get; set; }
    public int Number { get; set; }
    public string Text { get; set; } = "";
}

public class AiJob : OwnedEntity
{
    public JobType Type { get; set; }
    public Guid TargetId { get; set; }
    public string Payload { get; set; } = "{}";
    public JobStatus Status { get; set; }
    public int Total { get; set; }
    public int Done { get; set; }
    public string? Error { get; set; }
}

public class Question : OwnedEntity
{
    public Guid LectureId { get; set; }
    public Guid SlideId { get; set; }
    public QuestionType Type { get; set; }
    public Difficulty Difficulty { get; set; }
    public required string Text { get; set; }
    public string OptionsJson { get; set; } = "[]";
    public required string CorrectAnswer { get; set; }
    public string Explanation { get; set; } = "";
    public string Topic { get; set; } = "";
    public string? ReportReason { get; set; }
}

public class QuestionAttempt : OwnedEntity
{
    public Guid QuestionId { get; set; }
    public Guid? ExamId { get; set; }
    public string Answer { get; set; } = "";
    public bool? IsCorrect { get; set; }
}

public class Exam : OwnedEntity
{
    public required string Title { get; set; }
    public ExamStatus Status { get; set; }
    public int? DurationMinutes { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
}

public class ExamQuestion : OwnedEntity
{
    public Guid ExamId { get; set; }
    public Guid QuestionId { get; set; }
    public int Order { get; set; }
    public string? Answer { get; set; }
    public bool IsFlagged { get; set; }
}

public class Flashcard : OwnedEntity
{
    public Guid? LectureId { get; set; }
    public Guid? SlideId { get; set; }
    public required string Front { get; set; }
    public required string Back { get; set; }
    public bool IsHard { get; set; }
    public double Ease { get; set; } = 2.5;
    public int IntervalDays { get; set; }
    public int Repetitions { get; set; }
    public DateTime DueAt { get; set; } = DateTime.UtcNow;
}

public class StudyDocument : OwnedEntity
{
    public Guid LectureId { get; set; }
    public DocumentKind Kind { get; set; }
    public required string Language { get; set; }
    public required string Content { get; set; }
}

public class Note : OwnedEntity
{
    public Guid? LectureId { get; set; }
    public Guid? SlideId { get; set; }
    public Guid? QuestionId { get; set; }
    public required string Title { get; set; }
    public string Body { get; set; } = "";
}

public class ChatMessage : OwnedEntity
{
    public Guid? LectureId { get; set; }
    public required string Role { get; set; }
    public required string Content { get; set; }
}

public class StudySession : OwnedEntity
{
    public Guid? LectureId { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }
    public int Minutes { get; set; }
}

public class PlanTask : OwnedEntity
{
    public Guid? LectureId { get; set; }
    public required string Title { get; set; }
    public PlanTaskKind Kind { get; set; }
    public DateOnly DueDate { get; set; }
    public DateTime? DoneAt { get; set; }
}
