using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Exams;

public record ExamView(ExamSummary Exam, List<ExamItem> Items);
