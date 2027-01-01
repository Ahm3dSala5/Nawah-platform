using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;
using System.Text;

namespace FinalQ.Application.Study;

public record ChatRequest(
    string Message,
    Guid? LectureId,
    int? SlideNumber,
    string Level = "Intermediate");
