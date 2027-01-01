using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class Country : BaseEntity
{
    public required string Code { get; set; }
    public required string NameAr { get; set; }
    public required string NameEn { get; set; }
}
