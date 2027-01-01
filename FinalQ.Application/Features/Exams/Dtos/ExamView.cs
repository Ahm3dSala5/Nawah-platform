using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Exams;

public record ExamView(ExamSummary Exam, List<ExamItem> Items);
