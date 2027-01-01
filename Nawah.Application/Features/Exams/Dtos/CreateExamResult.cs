using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Exams;

public record CreateExamResult(Guid ExamId, Guid JobId);
