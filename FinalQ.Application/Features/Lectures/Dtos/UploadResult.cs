using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Lectures;

public record UploadResult(LectureDto Lecture, Guid JobId);
