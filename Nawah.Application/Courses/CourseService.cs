using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Nawah.Application.Abstractions;
using Nawah.Application.Common;
using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Courses;

public record CourseRequest(
    [Required, StringLength(150)] string Name,
    [StringLength(30)] string? Code,
    [Range(1, 10)] int? AcademicYear,
    [Range(1, 4)] int? Semester,
    bool IsElective,
    Discipline Discipline);

public record MaterialDto(Guid Id, Guid CourseId, string Title, string FileName, long SizeBytes,
    MaterialStatus Status, DateTime CreatedAt);

public record MaterialFile(Stream Content, string ContentType, string FileName);

public class CourseService(IUnitOfWork uow, IFileStorage storage)
{
    public const long MaxFileBytes = 50 * 1024 * 1024;

    // The content type is derived from the extension, never taken from the client.
    private static readonly Dictionary<string, string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".txt"] = "text/plain",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg"
    };

    public Task<List<Course>> ListAsync(Guid userId, CancellationToken ct) =>
        uow.Repository<Course>().Query().Where(c => c.OwnerId == userId).OrderBy(c => c.Name).ToListAsync(ct);

    public async Task<Course> CreateAsync(Guid userId, CourseRequest r, CancellationToken ct)
    {
        var course = new Course { OwnerId = userId, Name = r.Name.Trim() };
        Apply(course, r);
        await uow.Repository<Course>().AddAsync(course, ct);
        await uow.SaveChangesAsync(ct);
        return course;
    }

    public async Task<Course> UpdateAsync(Guid userId, Guid id, CourseRequest r, CancellationToken ct)
    {
        var course = await OwnedCourseAsync(userId, id, ct);
        Apply(course, r);
        await uow.SaveChangesAsync(ct);
        return course;
    }

    public async Task DeleteAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var course = await OwnedCourseAsync(userId, id, ct);
        if (await uow.Repository<StudyMaterial>().Query().AnyAsync(m => m.CourseId == id, ct))
            throw AppException.Conflict("Delete the course's files first.");
        uow.Repository<Course>().Remove(course);
        await uow.SaveChangesAsync(ct);
    }

    public async Task<List<MaterialDto>> MaterialsAsync(Guid userId, Guid courseId, CancellationToken ct)
    {
        await OwnedCourseAsync(userId, courseId, ct);
        return await uow.Repository<StudyMaterial>().Query()
            .Where(m => m.CourseId == courseId && m.OwnerId == userId)
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => new MaterialDto(m.Id, m.CourseId, m.Title, m.FileName, m.SizeBytes, m.Status, m.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<MaterialDto> UploadAsync(Guid userId, Guid courseId, string fileName, long size,
        Stream content, CancellationToken ct)
    {
        await OwnedCourseAsync(userId, courseId, ct);
        var name = Path.GetFileName(fileName);
        var extension = Path.GetExtension(name);
        if (!Allowed.TryGetValue(extension, out var contentType))
            throw AppException.Invalid("Unsupported file type.");
        if (size is <= 0 or > MaxFileBytes)
            throw AppException.Invalid("File must be between 1 byte and 50 MB.");
        if (name.Length > 200)
            throw AppException.Invalid("File name is too long.");

        var key = await storage.SaveAsync(content, extension.ToLowerInvariant(), ct);
        var material = new StudyMaterial
        {
            OwnerId = userId, CourseId = courseId, Title = Path.GetFileNameWithoutExtension(name),
            FileName = name, ContentType = contentType, SizeBytes = size, StorageKey = key
        };
        try
        {
            await uow.Repository<StudyMaterial>().AddAsync(material, ct);
            await uow.SaveChangesAsync(ct);
        }
        catch
        {
            storage.Delete(key);
            throw;
        }
        return new MaterialDto(material.Id, courseId, material.Title, name, size, material.Status, material.CreatedAt);
    }

    public async Task<MaterialFile> DownloadAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var m = await OwnedMaterialAsync(userId, id, ct);
        return new MaterialFile(storage.OpenRead(m.StorageKey), m.ContentType, m.FileName);
    }

    public async Task DeleteMaterialAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var m = await OwnedMaterialAsync(userId, id, ct);
        uow.Repository<StudyMaterial>().Remove(m);
        await uow.SaveChangesAsync(ct);
        storage.Delete(m.StorageKey);
    }

    private static void Apply(Course c, CourseRequest r) =>
        (c.Name, c.Code, c.AcademicYear, c.Semester, c.IsElective, c.Discipline) =
        (r.Name.Trim(), r.Code, r.AcademicYear, r.Semester, r.IsElective, r.Discipline);

    private async Task<Course> OwnedCourseAsync(Guid userId, Guid id, CancellationToken ct) =>
        await uow.Repository<Course>().Query().FirstOrDefaultAsync(c => c.Id == id && c.OwnerId == userId, ct)
            ?? throw AppException.NotFound("Course");

    private async Task<StudyMaterial> OwnedMaterialAsync(Guid userId, Guid id, CancellationToken ct) =>
        await uow.Repository<StudyMaterial>().Query().FirstOrDefaultAsync(m => m.Id == id && m.OwnerId == userId, ct)
            ?? throw AppException.NotFound("File");
}
