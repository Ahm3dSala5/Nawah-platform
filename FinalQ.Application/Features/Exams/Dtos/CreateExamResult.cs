using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Exams;

public record CreateExamResult(Guid ExamId, Guid JobId);
