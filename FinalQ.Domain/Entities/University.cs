using FinalQ.Domain.Common;
using FinalQ.Domain.Enums;

namespace FinalQ.Domain.Entities;

public class University : BaseEntity
{
    public Guid CountryId { get; set; }
    public required string NameAr { get; set; }
    public required string NameEn { get; set; }
    public UniversityType Type { get; set; }
    public bool IsApproved { get; set; }
    public Guid? RequestedByUserId { get; set; }
}
