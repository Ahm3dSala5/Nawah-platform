using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Academic;

public record FacultyDto(Guid Id, string NameAr, string NameEn, Discipline Discipline);
