using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Lectures;

public record UploadResult(LectureDto Lecture, Guid JobId);
