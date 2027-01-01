using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Auth;

public record RegisterRequest(
    string FullName,
    string Email,
    string Password,
    Guid UniversityId,
    Guid FacultyId);
