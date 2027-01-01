using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Study;

public record FlashcardRequest(
    string Front,
    string Back,
    Guid? LectureId,
    bool IsHard = false);
