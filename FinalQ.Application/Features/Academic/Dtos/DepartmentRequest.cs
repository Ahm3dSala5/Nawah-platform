using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Academic;

public record DepartmentRequest(
    Guid FacultyId,
    string NameAr,
    string NameEn);
