using Nawah.Domain.Entities;
using Nawah.Domain.Enums;
using System.Text.Json;

namespace Nawah.Application.Generation;

public record GenerateQuestionsRequest(
    List<QuestionType>? Types,
    Difficulty? Difficulty,
    string? Language,
    int PerSlide = 3,
    int? FromSlide = null,
    int? ToSlide = null);
