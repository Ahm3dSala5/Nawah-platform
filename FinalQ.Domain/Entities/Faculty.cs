using FinalQ.Domain.Enums;
using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class Faculty : BaseEntity
{
    public Guid UniversityId { get; set; }
    public required string NameAr { get; set; }
    public required string NameEn { get; set; }
    public Discipline Discipline { get; set; }
}
