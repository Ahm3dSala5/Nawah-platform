using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Lectures;

public record LectureFile(Stream Content, string ContentType, string FileName);
