using Nawah.Domain.Entities;
using Nawah.Domain.Enums;
using System.Text;

namespace Nawah.Application.Study;

public record ChatRequest(
    string Message,
    Guid? LectureId,
    int? SlideNumber,
    string Level = "Intermediate");
