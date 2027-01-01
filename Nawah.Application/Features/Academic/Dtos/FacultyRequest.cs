using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Academic;

public record FacultyRequest(
    Guid UniversityId,
    string NameAr,
    string NameEn,
    Discipline Discipline);
