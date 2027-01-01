using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using FinalQ.API.Extensions;
using FinalQ.Application.Progress;
using FinalQ.Application.Study;

namespace FinalQ.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class ProgressController(StudyService study, ProgressService progress) : ControllerBase
{
    [HttpGet("dashboard")]
    public Task<Dashboard> Dashboard(DateOnly today, CancellationToken ct) =>
        study.DashboardAsync(User.Id(), today, ct);

    [HttpGet("progress/weak-concepts")]
    public Task<List<WeakConcept>> Weak(CancellationToken ct) =>
        progress.WeakConceptsAsync(User.Id(), ct);

    [HttpGet("progress/analytics")]
    public Task<Analytics> Analytics(CancellationToken ct) =>
        progress.AnalyticsAsync(User.Id(), ct);
}
