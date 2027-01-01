using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using FinalQ.API.Extensions;
using FinalQ.Application.Exams;

namespace FinalQ.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class QuestionsController(PracticeService practice) : ControllerBase
{
    [EnableRateLimiting("ai")]
    [HttpPost("questions/{id:guid}/answer")]
    public Task<AnswerResult> Answer(Guid id, AnswerRequest r, CancellationToken ct) =>
        practice.AnswerAsync(User.Id(), id, r, ct);

    [HttpPut("attempts/{id:guid}/grade")]
    public async Task<IActionResult> SelfGrade(Guid id, SelfGradeRequest r, CancellationToken ct)
    {
        await practice.SelfGradeAsync(User.Id(), id, r, ct);
        return NoContent();
    }

    [HttpPost("questions/{id:guid}/report")]
    public async Task<IActionResult> Report(Guid id, ReportRequest r, CancellationToken ct)
    {
        await practice.ReportAsync(User.Id(), id, r, ct);
        return NoContent();
    }
}
