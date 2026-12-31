using Microsoft.EntityFrameworkCore;
using Nawah.Domain.Entities;

namespace Nawah.Infrastructure.Persistence;

public class NawahContext(DbContextOptions<NawahContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(100);
            e.Property(x => x.Email).HasMaxLength(256);
            e.HasIndex(x => x.Email).IsUnique();
        });
        b.Entity<RefreshToken>(e =>
        {
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.Property(x => x.DeviceName).HasMaxLength(100);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<UserToken>(e =>
        {
            e.Property(x => x.TokenHash).HasMaxLength(64);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Country>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(2);
            e.HasIndex(x => x.Code).IsUnique();
            e.HasData(
                Seed("11111111-0000-0000-0000-000000000001", "EG", "مصر", "Egypt"),
                Seed("11111111-0000-0000-0000-000000000002", "SA", "السعودية", "Saudi Arabia"),
                Seed("11111111-0000-0000-0000-000000000003", "AE", "الإمارات", "United Arab Emirates"),
                Seed("11111111-0000-0000-0000-000000000004", "JO", "الأردن", "Jordan"));
        });
        b.Entity<University>().HasOne<Country>().WithMany().HasForeignKey(x => x.CountryId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Faculty>().HasOne<University>().WithMany().HasForeignKey(x => x.UniversityId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Department>().HasOne<Faculty>().WithMany().HasForeignKey(x => x.FacultyId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<StudentProfile>(e =>
        {
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne<User>().WithOne().HasForeignKey<StudentProfile>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Folder>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(150);
            e.HasIndex(x => x.OwnerId);
        });
        b.Entity<Lecture>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.FileName).HasMaxLength(200);
            e.Property(x => x.Tags).HasMaxLength(500);
            e.HasIndex(x => new { x.OwnerId, x.FolderId });
        });
        b.Entity<Slide>(e =>
        {
            e.HasIndex(x => new { x.LectureId, x.Number }).IsUnique();
            e.HasOne<Lecture>().WithMany().HasForeignKey(x => x.LectureId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Question>(e =>
        {
            e.HasIndex(x => new { x.OwnerId, x.LectureId });
            e.HasIndex(x => x.SlideId);
            e.HasOne<Lecture>().WithMany().HasForeignKey(x => x.LectureId).OnDelete(DeleteBehavior.Cascade);
            // NoAction: SQL Server rejects a second cascade path from Lecture.
            e.HasOne<Slide>().WithMany().HasForeignKey(x => x.SlideId).OnDelete(DeleteBehavior.NoAction);
        });
        b.Entity<QuestionAttempt>(e =>
        {
            e.HasIndex(x => x.OwnerId);
            e.HasOne<Question>().WithMany().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Exam>().HasIndex(x => x.OwnerId);
        b.Entity<ExamQuestion>(e =>
        {
            e.HasIndex(x => new { x.ExamId, x.QuestionId }).IsUnique();
            e.HasOne<Exam>().WithMany().HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Question>().WithMany().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<StudyDocument>(e =>
        {
            e.HasIndex(x => x.LectureId);
            e.HasOne<Lecture>().WithMany().HasForeignKey(x => x.LectureId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<AiJob>().HasIndex(x => new { x.OwnerId, x.Status });
        b.Entity<Flashcard>().HasIndex(x => new { x.OwnerId, x.DueAt });
        b.Entity<Note>().HasIndex(x => x.OwnerId);
        b.Entity<ChatMessage>(e =>
        {
            e.Property(x => x.Role).HasMaxLength(20);
            e.HasIndex(x => new { x.OwnerId, x.LectureId });
        });
        b.Entity<StudySession>().HasIndex(x => x.OwnerId);
        b.Entity<PlanTask>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200);
            e.HasIndex(x => new { x.OwnerId, x.DueDate });
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAt = DateTime.UtcNow;
        return base.SaveChangesAsync(cancellationToken);
    }

    private static Country Seed(string id, string code, string ar, string en) => new()
    {
        Id = Guid.Parse(id), Code = code, NameAr = ar, NameEn = en,
        CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
    };
}
