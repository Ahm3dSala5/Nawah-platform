using Microsoft.EntityFrameworkCore;
using FinalQ.Application.Abstractions;
using FinalQ.Application.Common;
using FinalQ.Domain.Entities;

namespace FinalQ.Application.Account;

public class AccountService(IUnitOfWork uow, IPasswordService passwords, IFileStorage storage)
{
    public async Task<MeDto> MeAsync(Guid userId, CancellationToken ct)
    {
        var user = await uow.Repository<User>().GetByIdAsync(userId, ct) ?? throw AppException.NotFound("User");
        return new MeDto(user.Id, user.FullName, user.Email, user.IsAdmin);
    }

    public async Task<object> ExportAsync(Guid userId, CancellationToken ct)
    {
        var user = await uow.Repository<User>().GetByIdAsync(userId, ct) ?? throw AppException.NotFound("User");
        return new
        {
            user.FullName, user.Email, user.CreatedAt,
            Profile = await uow.Repository<StudentProfile>().Query().FirstOrDefaultAsync(p => p.UserId == userId, ct),
            Lectures = await uow.Owned<Lecture>(userId).Select(l => new { l.Id, l.Title, l.FileName }).ToListAsync(ct),
            Questions = await uow.Owned<Question>(userId).ToListAsync(ct),
            Attempts = await uow.Owned<QuestionAttempt>(userId).ToListAsync(ct),
            Exams = await uow.Owned<Exam>(userId).ToListAsync(ct),
            Flashcards = await uow.Owned<Flashcard>(userId).ToListAsync(ct),
            Documents = await uow.Owned<StudyDocument>(userId).ToListAsync(ct),
            Notes = await uow.Owned<Note>(userId).ToListAsync(ct),
            Chat = await uow.Owned<ChatMessage>(userId).ToListAsync(ct),
            Sessions = await uow.Owned<StudySession>(userId).ToListAsync(ct),
            Plan = await uow.Owned<PlanTask>(userId).ToListAsync(ct)
        };
    }

    public async Task DeleteAsync(Guid userId, DeleteAccountRequest r, CancellationToken ct)
    {
        var user = await uow.Repository<User>().GetByIdAsync(userId, ct) ?? throw AppException.NotFound("User");
        if (!passwords.Verify(user, r.Password)) throw AppException.Invalid("Wrong password.");
        var files = await uow.Owned<Lecture>(userId).Select(l => l.StorageKey).ToListAsync(ct);

        // Children of lectures and exams cascade; tokens and profile cascade from the user.
        await uow.RemoveWhereAsync(uow.Owned<Exam>(userId), ct);
        await uow.RemoveWhereAsync(uow.Owned<Lecture>(userId), ct);
        await uow.RemoveWhereAsync(uow.Owned<Folder>(userId), ct);
        await uow.RemoveWhereAsync(uow.Owned<AiJob>(userId), ct);
        await uow.RemoveWhereAsync(uow.Owned<Flashcard>(userId), ct);
        await uow.RemoveWhereAsync(uow.Owned<Note>(userId), ct);
        await uow.RemoveWhereAsync(uow.Owned<ChatMessage>(userId), ct);
        await uow.RemoveWhereAsync(uow.Owned<StudySession>(userId), ct);
        await uow.RemoveWhereAsync(uow.Owned<PlanTask>(userId), ct);
        await uow.RemoveWhereAsync(uow.Owned<Subscription>(userId), ct);
        await uow.RemoveWhereAsync(uow.Owned<UsageRecord>(userId), ct);
        await uow.RemoveWhereAsync(uow.Owned<StudyGroup>(userId), ct);
        await uow.RemoveWhereAsync(uow.Repository<GroupMember>().Query().Where(m => m.UserId == userId), ct);
        await uow.RemoveWhereAsync(uow.Repository<GroupMessage>().Query().Where(m => m.UserId == userId), ct);
        uow.Repository<User>().Remove(user);
        await uow.SaveChangesAsync(ct);
        foreach (var key in files) storage.Delete(key);
    }
}
