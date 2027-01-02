using Microsoft.EntityFrameworkCore;
using FinalQ.Application.Abstractions;
using FinalQ.Application.Common;
using FinalQ.Application.Generation;
using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Lectures;

public class LectureService(IUnitOfWork uow, IFileStorage storage, JobService jobs, UsageService usage,
    IDocumentConverter converter)
{
    public const long MaxFileBytes = 50 * 1024 * 1024;

    // The content type is derived from the extension, never taken from the client.
    private static readonly Dictionary<string, string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".txt"] = "text/plain",
        [".doc"] = "application/msword",
        [".ppt"] = "application/vnd.ms-powerpoint",
        [".odt"] = "application/vnd.oasis.opendocument.text",
        [".odp"] = "application/vnd.oasis.opendocument.presentation",
        [".rtf"] = "application/rtf",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg"
    };

    public async Task<List<Folder>> FoldersAsync(Guid userId, CancellationToken ct) =>
        await uow.Owned<Folder>(userId).OrderBy(f => f.Name).ToListAsync(ct);

    public async Task<Guid> CreateFolderAsync(Guid userId, FolderRequest r, CancellationToken ct)
    {
        if (r.ParentId is { } parent) await uow.GetOwnedAsync<Folder>(userId, parent, ct);
        return await uow.CreateAsync(new Folder { OwnerId = userId, ParentId = r.ParentId, Name = r.Name.Trim() }, ct);
    }

    public async Task DeleteFolderAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var folder = await uow.GetOwnedAsync<Folder>(userId, id, ct);
        if (await uow.Owned<Folder>(userId).AnyAsync(f => f.ParentId == id, ct) ||
            await uow.Owned<Lecture>(userId).AnyAsync(l => l.FolderId == id, ct))
            throw AppException.Conflict("Folder is not empty.");
        uow.Repository<Folder>().Remove(folder);
        await uow.SaveChangesAsync(ct);
    }

    public async Task<List<LectureDto>> ListAsync(Guid userId, Guid? folderId, string? search,
        bool favorites, bool archived, CancellationToken ct)
    {
        var query = uow.Owned<Lecture>(userId).Where(l => l.IsArchived == archived);
        if (folderId is not null) query = query.Where(l => l.FolderId == folderId);
        if (favorites) query = query.Where(l => l.IsFavorite);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var slides = uow.Owned<Slide>(userId);
            query = query.Where(l => l.Title.Contains(search) || l.Tags.Contains(search) ||
                slides.Any(s => s.LectureId == l.Id && s.Text.Contains(search)));
        }
        var lectures = await query.OrderByDescending(l => l.CreatedAt).ToListAsync(ct);
        return lectures.Select(LectureDto.From).ToList();
    }

    public async Task<UploadResult> UploadAsync(Guid userId, Guid? folderId, string fileName, long size,
        Stream content, CancellationToken ct)
    {
        if (folderId is { } folder) await uow.GetOwnedAsync<Folder>(userId, folder, ct);
        var name = Path.GetFileName(fileName);
        var extension = Path.GetExtension(name).ToLowerInvariant();
        if (!Allowed.TryGetValue(extension, out var contentType))
            throw AppException.Invalid("Unsupported file type.");
        if (size is <= 0 or > MaxFileBytes) throw AppException.Invalid("File must be between 1 byte and 50 MB.");
        if (name.Length > 200) throw AppException.Invalid("File name is too long.");

        await usage.EnsureAsync(userId, UsageMetric.Lectures, ct);
        var limits = await usage.LimitsAsync(userId, ct);
        var stored = await uow.Owned<Lecture>(userId).SumAsync(l => l.SizeBytes, ct);
        if (stored + size > limits.StorageBytes)
            throw new AppException(402, "quota", "Your library storage is full.");

        var key = await storage.SaveAsync(content, extension, ct);
        var lecture = new Lecture
        {
            OwnerId = userId, FolderId = folderId, Title = Path.GetFileNameWithoutExtension(name),
            FileName = name, ContentType = contentType, SizeBytes = size, StorageKey = key
        };
        try { await uow.CreateAsync(lecture, ct); }
        catch
        {
            storage.Delete(key);
            throw;
        }
        await usage.RecordAsync(userId, UsageMetric.Lectures, 1, ct);
        var jobId = await jobs.StartAsync(userId, JobType.Extract, lecture.Id, new { }, ct);
        return new UploadResult(LectureDto.From(lecture), jobId);
    }

    public async Task<LectureDto> UpdateAsync(Guid userId, Guid id, UpdateLectureRequest r, CancellationToken ct)
    {
        var lecture = await uow.GetOwnedAsync<Lecture>(userId, id, ct);
        if (r.MoveToRoot == true) lecture.FolderId = null;
        else if (r.FolderId is { } folder)
        {
            await uow.GetOwnedAsync<Folder>(userId, folder, ct);
            lecture.FolderId = folder;
        }
        lecture.Title = r.Title?.Trim() ?? lecture.Title;
        lecture.Tags = r.Tags?.Trim() ?? lecture.Tags;
        lecture.IsFavorite = r.IsFavorite ?? lecture.IsFavorite;
        lecture.IsArchived = r.IsArchived ?? lecture.IsArchived;
        await uow.SaveChangesAsync(ct);
        return LectureDto.From(lecture);
    }

    // Slides with their questions underneath. Answers are revealed only by answering.
    public async Task<List<SlideDto>> SlidesAsync(Guid userId, Guid lectureId, int page, int pageSize,
        CancellationToken ct)
    {
        await uow.GetOwnedAsync<Lecture>(userId, lectureId, ct);
        page = Math.Clamp(page, 1, 10_000);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var slides = await uow.Owned<Slide>(userId).Where(s => s.LectureId == lectureId)
            .OrderBy(s => s.Number).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var ids = slides.Select(s => s.Id).ToList();
        var questions = await uow.Owned<Question>(userId).Where(q => ids.Contains(q.SlideId))
            .OrderBy(q => q.CreatedAt).ToListAsync(ct);
        return slides.Select(s => new SlideDto(s.Id, s.Number, s.Text, s.StudentHighlight,
            questions.Where(q => q.SlideId == s.Id).Select(q => QuestionDto.From(q, s.Number)).ToList())).ToList();
    }

    public async Task HighlightAsync(Guid userId, Guid slideId, HighlightRequest r, CancellationToken ct)
    {
        var slide = await uow.GetOwnedAsync<Slide>(userId, slideId, ct);
        slide.StudentHighlight = r.Text.Trim();
        await uow.SaveChangesAsync(ct);
    }

    public async Task<List<StudyDocument>> DocumentsAsync(Guid userId, Guid lectureId, CancellationToken ct) =>
        await uow.Owned<StudyDocument>(userId).Where(d => d.LectureId == lectureId)
            .OrderByDescending(d => d.CreatedAt).ToListAsync(ct);

    public async Task<LectureFile> DownloadAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var l = await uow.GetOwnedAsync<Lecture>(userId, id, ct);
        return new LectureFile(storage.OpenRead(l.StorageKey), l.ContentType, l.FileName);
    }

    // The lecture as its author made it: PDFs and images as they are, everything else rendered to PDF.
    public async Task<LectureFile> PreviewAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var l = await uow.GetOwnedAsync<Lecture>(userId, id, ct);
        var extension = Path.GetExtension(l.StorageKey).ToLowerInvariant();
        if (extension is ".pdf" or ".png" or ".jpg" or ".jpeg")
            return new LectureFile(storage.OpenRead(l.StorageKey), l.ContentType, l.FileName);
        if (await converter.ConvertAsync(l.StorageKey, "pdf", ct) is { } pdf)
            return new LectureFile(pdf, "application/pdf", l.Title + ".pdf");
        throw new AppException(404, "preview_unavailable", "This file cannot be shown in its original form.");
    }

    public async Task DeleteAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var lecture = await uow.GetOwnedAsync<Lecture>(userId, id, ct);
        // Slides, questions, attempts and documents cascade in the database.
        await uow.RemoveWhereAsync(uow.Owned<Flashcard>(userId).Where(f => f.LectureId == id), ct);
        foreach (var note in await uow.Owned<Note>(userId).Where(n => n.LectureId == id).ToListAsync(ct))
            (note.LectureId, note.SlideId, note.QuestionId) = (null, null, null);
        await uow.RemoveWhereAsync(uow.Owned<ChatMessage>(userId).Where(m => m.LectureId == id), ct);
        uow.Repository<Lecture>().Remove(lecture);
        await uow.SaveChangesAsync(ct);
        storage.Delete(lecture.StorageKey);
    }
}
