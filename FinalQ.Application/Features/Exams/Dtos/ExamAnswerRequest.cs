using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Exams;

public record ExamAnswerRequest(string? Answer, bool? IsFlagged);
