using Nawah.Application.Generation;
using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Exams;

public record ExamItem(int Order, QuestionDto Question, string? Answer, bool IsFlagged);
