using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Nawah.Application.Exams;

namespace Nawah.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class ExamsController(ExamService exams, PracticeService practice) : ControllerBase
{
    [HttpPost("questions/{id:guid}/answer")]
    public Task<AnswerResult> Practice(Guid id, AnswerRequest r, CancellationToken ct) =>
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

    [HttpPost("exams")]
    [EnableRateLimiting("ai")]
    public Task<CreateExamResult> Create(CreateExamRequest r, CancellationToken ct) =>
        exams.CreateAsync(User.Id(), r, ct);

    [HttpGet("exams")]
    public Task<List<ExamSummary>> List(CancellationToken ct) => exams.ListAsync(User.Id(), ct);

    [HttpPost("exams/{id:guid}/start")]
    public Task<ExamView> Start(Guid id, CancellationToken ct) => exams.StartAsync(User.Id(), id, ct);

    [HttpPut("exams/{id:guid}/questions/{questionId:guid}")]
    public async Task<IActionResult> Answer(Guid id, Guid questionId, ExamAnswerRequest r, CancellationToken ct)
    {
        await exams.AnswerAsync(User.Id(), id, questionId, r, ct);
        return NoContent();
    }

    [HttpPost("exams/{id:guid}/submit")]
    public Task<ExamResult> Submit(Guid id, CancellationToken ct) => exams.SubmitAsync(User.Id(), id, ct);

    [HttpGet("exams/{id:guid}/result")]
    public Task<ExamResult> Result(Guid id, CancellationToken ct) => exams.ResultAsync(User.Id(), id, ct);
}
