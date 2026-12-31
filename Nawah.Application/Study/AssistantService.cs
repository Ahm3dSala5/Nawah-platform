using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Nawah.Application.Abstractions;
using Nawah.Application.Common;
using Nawah.Application.Generation;
using Nawah.Domain.Entities;

namespace Nawah.Application.Study;

public record ChatRequest(
    [Required, StringLength(4000)] string Message,
    Guid? LectureId,
    [Range(1, 1000)] int? SlideNumber,
    [RegularExpression("Beginner|Simple|Intermediate|Advanced|Expert")] string Level = "Intermediate");

public class AssistantService(IUnitOfWork uow, IAiClient ai)
{
    public async Task<List<ChatMessage>> HistoryAsync(Guid userId, Guid? lectureId, CancellationToken ct)
    {
        var latest = await uow.Owned<ChatMessage>(userId).Where(m => m.LectureId == lectureId)
            .OrderByDescending(m => m.CreatedAt).Take(100).ToListAsync(ct);
        latest.Reverse();
        return latest;
    }

    public async Task<ChatMessage> AskAsync(Guid userId, ChatRequest r, CancellationToken ct)
    {
        var context = new StringBuilder();
        if (r.LectureId is { } lectureId)
        {
            await uow.GetOwnedAsync<Lecture>(userId, lectureId, ct);
            var query = uow.Owned<Slide>(userId).Where(s => s.LectureId == lectureId);
            if (r.SlideNumber is { } number) query = query.Where(s => s.Number == number);
            foreach (var slide in await query.OrderBy(s => s.Number).ToListAsync(ct))
            {
                if (context.Length + slide.Text.Length > 100_000)
                {
                    context.Append("(The rest of the lecture was left out because it is too long.)\n");
                    break;
                }
                context.Append($"<slide number=\"{slide.Number}\">\n{slide.Text}\n</slide>\n");
            }
        }
        var profile = await uow.Repository<StudentProfile>().Query().FirstOrDefaultAsync(p => p.UserId == userId, ct);
        var system =
            $"You are a study assistant. Explain at {r.Level} level in language " +
            $"'{profile?.ExplanationLanguage ?? "ar"}'. {QuestionGenerator.Guard} " +
            "Say clearly which parts come from the student's slides (cite [slide N]) and which are general " +
            "knowledge, and say when you are not sure.\n" + context;

        var history = await HistoryAsync(userId, r.LectureId, ct);
        var turns = history.TakeLast(12).Select(m => new AiTurn(m.Role, m.Content))
            .Append(new AiTurn("user", r.Message)).ToList();
        while (turns[0].Role != "user") turns.RemoveAt(0);
        var reply = await ai.CompleteAsync(system, turns, null, 4096, ct);

        var question = new ChatMessage { OwnerId = userId, LectureId = r.LectureId, Role = "user", Content = r.Message };
        var answer = new ChatMessage
        {
            OwnerId = userId, LectureId = r.LectureId, Role = "assistant", Content = reply,
            CreatedAt = question.CreatedAt.AddMilliseconds(1)
        };
        await uow.Repository<ChatMessage>().AddAsync(question, ct);
        await uow.CreateAsync(answer, ct);
        return answer;
    }
}
