using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Nawah.Application.Account;
using Nawah.Application.Study;
using Nawah.Domain.Entities;

namespace Nawah.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class StudyController(StudyService study, FlashcardService cards, AssistantService assistant,
    AccountService account) : ControllerBase
{
    [HttpGet("dashboard")]
    public Task<Dashboard> Dashboard(DateOnly today, CancellationToken ct) =>
        study.DashboardAsync(User.Id(), today, ct);

    [HttpGet("flashcards")]
    public Task<List<Flashcard>> Cards(Guid? lectureId, bool dueOnly, CancellationToken ct) =>
        cards.ListAsync(User.Id(), lectureId, dueOnly, ct);

    [HttpPost("flashcards")]
    public Task<Guid> CreateCard(FlashcardRequest r, CancellationToken ct) => cards.CreateAsync(User.Id(), r, ct);

    [HttpPut("flashcards/{id:guid}")]
    public async Task<IActionResult> UpdateCard(Guid id, FlashcardRequest r, CancellationToken ct)
    {
        await cards.UpdateAsync(User.Id(), id, r, ct);
        return NoContent();
    }

    [HttpDelete("flashcards/{id:guid}")]
    public async Task<IActionResult> DeleteCard(Guid id, CancellationToken ct)
    {
        await cards.DeleteAsync(User.Id(), id, ct);
        return NoContent();
    }

    [HttpPost("flashcards/{id:guid}/review")]
    public Task<Flashcard> Review(Guid id, ReviewRequest r, CancellationToken ct) =>
        cards.ReviewAsync(User.Id(), id, r, ct);

    [HttpGet("assistant/messages")]
    public Task<List<ChatMessage>> Messages(Guid? lectureId, CancellationToken ct) =>
        assistant.HistoryAsync(User.Id(), lectureId, ct);

    [HttpPost("assistant/messages")]
    [EnableRateLimiting("ai")]
    public Task<ChatMessage> Ask(ChatRequest r, CancellationToken ct) => assistant.AskAsync(User.Id(), r, ct);

    [HttpGet("notes")]
    public Task<List<Note>> Notes(Guid? lectureId, string? search, CancellationToken ct) =>
        study.NotesAsync(User.Id(), lectureId, search, ct);

    [HttpPost("notes")]
    public Task<Guid> CreateNote(NoteRequest r, CancellationToken ct) => study.CreateNoteAsync(User.Id(), r, ct);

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
    public Task<Guid> CreateTask(PlanTaskRequest r, CancellationToken ct) => study.CreateTaskAsync(User.Id(), r, ct);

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

    [HttpGet("me/export")]
    public Task<object> Export(CancellationToken ct) => account.ExportAsync(User.Id(), ct);

    [HttpDelete("me")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> DeleteAccount(DeleteAccountRequest r, CancellationToken ct)
    {
        await account.DeleteAsync(User.Id(), r, ct);
        return NoContent();
    }
}
