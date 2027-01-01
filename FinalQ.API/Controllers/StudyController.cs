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
public class StudyController(StudyService study) : ControllerBase
{
    [HttpGet("notes")]
    public Task<List<Note>> Notes(Guid? lectureId, string? search, CancellationToken ct) =>
        study.NotesAsync(User.Id(), lectureId, search, ct);

    [HttpPost("notes")]
    public Task<Guid> CreateNote(NoteRequest r, CancellationToken ct) =>
        study.CreateNoteAsync(User.Id(), r, ct);

    [HttpPut("notes/{id:guid}")]
    public async Task<IActionResult> UpdateNote(Guid id, NoteRequest r, CancellationToken ct)
    {
        await study.UpdateNoteAsync(User.Id(), id, r, ct);
        return NoContent();
    }

    [HttpDelete("notes/{id:guid}")]
    public async Task<IActionResult> DeleteNote(Guid id, CancellationToken ct)
    {
        await study.DeleteAsync<Note>(User.Id(), id, ct);
        return NoContent();
    }

    [HttpPost("study-sessions")]
    public Task<Guid> StartSession(SessionRequest r, CancellationToken ct) =>
        study.StartSessionAsync(User.Id(), r, ct);

    [HttpPost("study-sessions/{id:guid}/stop")]
    public Task<StudySession> StopSession(Guid id, CancellationToken ct) =>
        study.StopSessionAsync(User.Id(), id, ct);

    [HttpGet("plan")]
    public Task<List<PlanTask>> Plan(DateOnly from, DateOnly to, CancellationToken ct) =>
        study.PlanAsync(User.Id(), from, to, ct);

    [HttpPost("plan")]
    public Task<Guid> CreateTask(PlanTaskRequest r, CancellationToken ct) =>
        study.CreateTaskAsync(User.Id(), r, ct);

    [HttpPost("plan/generate")]
    public Task<List<PlanTask>> GeneratePlan(GeneratePlanRequest r, CancellationToken ct) =>
        study.GeneratePlanAsync(User.Id(), r, ct);

    [HttpPut("plan/{id:guid}")]
    public async Task<IActionResult> UpdateTask(Guid id, PlanTaskRequest r, CancellationToken ct)
    {
        await study.UpdateTaskAsync(User.Id(), id, r, ct);
        return NoContent();
    }

    [HttpDelete("plan/{id:guid}")]
    public async Task<IActionResult> DeleteTask(Guid id, CancellationToken ct)
    {
        await study.DeleteAsync<PlanTask>(User.Id(), id, ct);
        return NoContent();
    }
}
