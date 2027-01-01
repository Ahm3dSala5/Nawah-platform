using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;
using System.Text.Json;

namespace FinalQ.Application.Generation;

public record GenerateQuestionsRequest(
    List<QuestionType>? Types,
    Difficulty? Difficulty,
    string? Language,
    int PerSlide = 3,
    int? FromSlide = null,
    int? ToSlide = null);
