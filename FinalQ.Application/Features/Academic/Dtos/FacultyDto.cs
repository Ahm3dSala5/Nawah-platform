using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Academic;

public record FacultyDto(Guid Id, string NameAr, string NameEn, Discipline Discipline);
