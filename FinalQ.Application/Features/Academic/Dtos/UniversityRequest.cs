using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Academic;

public record UniversityRequest(
    Guid CountryId,
    string NameAr,
    string NameEn);
