using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using FinalQ.API.Extensions;
using FinalQ.Application.Generation;
using FinalQ.Domain.Enums;

namespace FinalQ.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class GenerationController(GenerationService generation, InsightService insights, JobService jobs) : ControllerBase
{
    [HttpPost("lectures/{id:guid}/questions")]
    [EnableRateLimiting("ai")]
    public async Task<IActionResult> Questions(Guid id, GenerateQuestionsRequest r, CancellationToken ct) =>
        Accepted(new { jobId = await generation.QuestionsAsync(User.Id(), id, r, ct) });

    [HttpPost("lectures/{id:guid}/flashcards")]
    [EnableRateLimiting("ai")]
    public async Task<IActionResult> Flashcards(Guid id, CancellationToken ct, int count = 20) =>
        Accepted(new { jobId = await generation.FlashcardsAsync(User.Id(), id, count, ct) });

    [HttpPost("lectures/{id:guid}/documents/{kind}")]
    [EnableRateLimiting("ai")]
    public async Task<IActionResult> Document(Guid id, DocumentKind kind, CancellationToken ct) =>
        Accepted(new { jobId = await generation.DocumentAsync(User.Id(), id, kind, ct) });

    [EnableRateLimiting("ai")]
    [HttpGet("slides/{id:guid}/insight")]
    public Task<SlideInsightDto> Insight(Guid id, CancellationToken ct, string language = "ar") =>
        insights.GetAsync(User.Id(), id, language, ct);

    [HttpGet("jobs/{id:guid}")]
    public Task<JobDto> Job(Guid id, CancellationToken ct) =>
        jobs.GetAsync(User.Id(), id, ct);
}
