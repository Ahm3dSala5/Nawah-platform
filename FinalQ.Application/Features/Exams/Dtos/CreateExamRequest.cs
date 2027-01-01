using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Exams;

// Choose lectures, a folder, or neither to cover everything uploaded.
public record CreateExamRequest(
    string Title,
    List<Guid>? LectureIds,
    Guid? FolderId,
    List<QuestionType>? Types,
    Difficulty? Difficulty,
    string? Language,
    int Count = 20,
    int? DurationMinutes = null);
