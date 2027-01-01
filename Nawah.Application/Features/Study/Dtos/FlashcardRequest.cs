using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Study;

public record FlashcardRequest(
    string Front,
    string Back,
    Guid? LectureId,
    bool IsHard = false);
