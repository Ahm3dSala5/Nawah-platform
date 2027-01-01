using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using FinalQ.API.Extensions;
using FinalQ.Application.Groups;

namespace FinalQ.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class GroupsController(GroupService groups) : ControllerBase
{
    [HttpGet("groups")]
    public Task<List<GroupDto>> Mine(CancellationToken ct) =>
        groups.MineAsync(User.Id(), ct);

    [HttpPost("groups")]
    public Task<Guid> Create(CreateGroupRequest r, CancellationToken ct) =>
        groups.CreateAsync(User.Id(), r, ct);

    [EnableRateLimiting("auth")]
    [HttpPost("groups/join")]
    public Task<Guid> Join(JoinGroupRequest r, CancellationToken ct) =>
        groups.JoinAsync(User.Id(), r, ct);

    [HttpGet("groups/{id:guid}/messages")]
    public Task<List<GroupMessageDto>> Messages(Guid id, CancellationToken ct) =>
        groups.MessagesAsync(User.Id(), id, ct);

    [HttpPost("groups/{id:guid}/messages")]
    public async Task<IActionResult> Send(Guid id, PostMessageRequest r, CancellationToken ct)
    {
        await groups.PostAsync(User.Id(), id, r, ct);
        return NoContent();
    }
}
