using Nawah.Domain.Common;

namespace Nawah.Domain.Entities;

public class Department : BaseEntity
{
    public Guid FacultyId { get; set; }
    public required string NameAr { get; set; }
    public required string NameEn { get; set; }
}
