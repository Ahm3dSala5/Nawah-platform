using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Academic;

public record UniversityRequest(
    Guid CountryId,
    string NameAr,
    string NameEn);
