using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Exams;

public record ExamAnswerRequest(string? Answer, bool? IsFlagged);
