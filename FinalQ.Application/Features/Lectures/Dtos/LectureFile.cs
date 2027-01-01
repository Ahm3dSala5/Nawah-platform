using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Lectures;

public record LectureFile(Stream Content, string ContentType, string FileName);
