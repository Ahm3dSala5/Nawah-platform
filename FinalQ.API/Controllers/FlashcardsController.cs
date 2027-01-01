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
public class FlashcardsController(FlashcardService cards) : ControllerBase
{
    [HttpGet("flashcards")]
    public Task<List<Flashcard>> List(Guid? lectureId, bool dueOnly, CancellationToken ct) =>
        cards.ListAsync(User.Id(), lectureId, dueOnly, ct);

    [HttpPost("flashcards")]
    public Task<Guid> Create(FlashcardRequest r, CancellationToken ct) =>
        cards.CreateAsync(User.Id(), r, ct);

    [HttpPut("flashcards/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, FlashcardRequest r, CancellationToken ct)
    {
        await cards.UpdateAsync(User.Id(), id, r, ct);
        return NoContent();
    }

    [HttpDelete("flashcards/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await cards.DeleteAsync(User.Id(), id, ct);
        return NoContent();
    }

    [HttpPost("flashcards/{id:guid}/review")]
    public Task<Flashcard> Review(Guid id, ReviewRequest r, CancellationToken ct) =>
        cards.ReviewAsync(User.Id(), id, r, ct);
}
