using FinalQ.Application.Generation;
using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Exams;

public record ExamItem(int Order, QuestionDto Question, string? Answer, bool IsFlagged);
