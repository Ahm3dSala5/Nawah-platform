using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Academic;

public record FacultyRequest(
    Guid UniversityId,
    string NameAr,
    string NameEn,
    Discipline Discipline);
