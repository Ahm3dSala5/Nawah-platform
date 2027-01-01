using Nawah.Domain.Enums;
using Nawah.Domain.Common;

namespace Nawah.Domain.Entities;

public class Faculty : BaseEntity
{
    public Guid UniversityId { get; set; }
    public required string NameAr { get; set; }
    public required string NameEn { get; set; }
    public Discipline Discipline { get; set; }
}
