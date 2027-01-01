using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;
using System.Text.Json;

namespace FinalQ.Application.Generation;

public record QuestionDto(Guid Id, Guid LectureId, Guid SlideId, int SlideNumber, QuestionType Type,
    Difficulty Difficulty, string Text, List<string> Options, string Topic)
{
    public static QuestionDto From(Question q, int slideNumber) => new(q.Id, q.LectureId, q.SlideId, slideNumber,
        q.Type, q.Difficulty, q.Text, Json.Options(q.OptionsJson).Select(o => o.Text).ToList(), q.Topic);
}
