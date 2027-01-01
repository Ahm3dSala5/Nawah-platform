using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using FinalQ.API.Extensions;
using FinalQ.Application.Study;
using FinalQ.Domain.Entities;

namespace FinalQ.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class AssistantController(AssistantService assistant) : ControllerBase
{
    [HttpGet("assistant/messages")]
    public Task<List<ChatMessage>> History(Guid? lectureId, CancellationToken ct) =>
        assistant.HistoryAsync(User.Id(), lectureId, ct);

    [EnableRateLimiting("ai")]
    [HttpPost("assistant/messages")]
    public Task<ChatMessage> Ask(ChatRequest r, CancellationToken ct) =>
        assistant.AskAsync(User.Id(), r, ct);
}
