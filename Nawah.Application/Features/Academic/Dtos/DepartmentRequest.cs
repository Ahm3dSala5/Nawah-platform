using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Academic;

public record DepartmentRequest(
    Guid FacultyId,
    string NameAr,
    string NameEn);
