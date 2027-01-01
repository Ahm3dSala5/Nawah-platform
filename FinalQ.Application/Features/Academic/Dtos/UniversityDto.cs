using FinalQ.Domain.Enums;

namespace FinalQ.Application.Academic;

public record UniversityDto(Guid Id, string NameAr, string NameEn, UniversityType Type);
