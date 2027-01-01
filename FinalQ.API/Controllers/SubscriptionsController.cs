using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using FinalQ.API.Extensions;
using FinalQ.Application.Subscriptions;

namespace FinalQ.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class SubscriptionsController(SubscriptionService subscriptions) : ControllerBase
{
    [HttpGet("subscription")]
    public Task<SubscriptionStatusDto> Status(CancellationToken ct) =>
        subscriptions.GetAsync(User.Id(), ct);

    [HttpPost("subscription")]
    public async Task<IActionResult> Subscribe(SubscribeRequest r, CancellationToken ct)
    {
        await subscriptions.RequestAsync(User.Id(), r, ct);
        return NoContent();
    }

    [Authorize(Roles = "admin")]
    [HttpGet("admin/subscriptions")]
    public Task<List<PendingSubscriptionDto>> Pending(CancellationToken ct) =>
        subscriptions.PendingAsync(ct);

    [Authorize(Roles = "admin")]
    [HttpPost("admin/subscriptions/{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        await subscriptions.ReviewAsync(id, approve: true, ct);
        return NoContent();
    }

    [Authorize(Roles = "admin")]
    [HttpPost("admin/subscriptions/{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id, CancellationToken ct)
    {
        await subscriptions.ReviewAsync(id, approve: false, ct);
        return NoContent();
    }
}
