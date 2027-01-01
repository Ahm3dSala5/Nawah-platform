using Nawah.Domain.Common;

namespace Nawah.Domain.Entities;

public class University : BaseEntity
{
    public Guid CountryId { get; set; }
    public required string NameAr { get; set; }
    public required string NameEn { get; set; }
    public bool IsApproved { get; set; }
    public Guid? RequestedByUserId { get; set; }
}
