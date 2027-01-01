using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;

namespace FinalQ.Application.Groups;

public class GroupService(IUnitOfWork uow)
{
    public async Task<List<GroupDto>> MineAsync(Guid userId, CancellationToken ct)
    {
        var members = uow.Repository<GroupMember>().Query();
        var ids = members.Where(m => m.UserId == userId).Select(m => m.GroupId);
        return await uow.Repository<StudyGroup>().Query().Where(g => ids.Contains(g.Id)).OrderBy(g => g.Name)
            .Select(g => new GroupDto(g.Id, g.Name, g.InviteCode, members.Count(m => m.GroupId == g.Id)))
            .ToListAsync(ct);
    }

    public async Task<Guid> CreateAsync(Guid userId, CreateGroupRequest r, CancellationToken ct)
    {
        var group = new StudyGroup
        {
            OwnerId = userId, Name = r.Name.Trim(), InviteCode = Convert.ToHexString(RandomNumberGenerator.GetBytes(5))
        };
        await uow.Repository<StudyGroup>().AddAsync(group, ct);
        await uow.CreateAsync(new GroupMember { GroupId = group.Id, UserId = userId }, ct);
        return group.Id;
    }

    public async Task<Guid> JoinAsync(Guid userId, JoinGroupRequest r, CancellationToken ct)
    {
        var code = r.Code.Trim().ToUpperInvariant();
        var group = await uow.Repository<StudyGroup>().Query().FirstOrDefaultAsync(g => g.InviteCode == code, ct)
            ?? throw AppException.NotFound("Group");
        if (!await IsMemberAsync(userId, group.Id, ct))
            await uow.CreateAsync(new GroupMember { GroupId = group.Id, UserId = userId }, ct);
        return group.Id;
    }

    public async Task<List<GroupMessageDto>> MessagesAsync(Guid userId, Guid groupId, CancellationToken ct)
    {
        await EnsureMemberAsync(userId, groupId, ct);
        var latest = await uow.Repository<GroupMessage>().Query().Where(m => m.GroupId == groupId)
            .OrderByDescending(m => m.CreatedAt).Take(100)
            .Join(uow.Repository<User>().Query(), m => m.UserId, u => u.Id,
                (m, u) => new GroupMessageDto(m.Id, u.FullName, m.Text, m.CreatedAt, m.UserId == userId))
            .ToListAsync(ct);
        return latest.OrderBy(m => m.CreatedAt).ToList();
    }

    public async Task PostAsync(Guid userId, Guid groupId, PostMessageRequest r, CancellationToken ct)
    {
        await EnsureMemberAsync(userId, groupId, ct);
        await uow.CreateAsync(new GroupMessage { GroupId = groupId, UserId = userId, Text = r.Text.Trim() }, ct);
    }

    private async Task<bool> IsMemberAsync(Guid userId, Guid groupId, CancellationToken ct) =>
        await uow.Repository<GroupMember>().Query().AnyAsync(m => m.GroupId == groupId && m.UserId == userId, ct);

    private async Task EnsureMemberAsync(Guid userId, Guid groupId, CancellationToken ct)
    {
        if (!await IsMemberAsync(userId, groupId, ct)) throw AppException.NotFound("Group");
    }
}
