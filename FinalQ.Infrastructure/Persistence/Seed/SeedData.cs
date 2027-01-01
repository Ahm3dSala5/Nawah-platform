using FinalQ.Domain.Entities;

namespace FinalQ.Infrastructure.Persistence.Seed;

public static class SeedData
{
    public static Country[] Countries =>
    [
        Country(1, "EG", "مصر", "Egypt"),
        Country(2, "SA", "السعودية", "Saudi Arabia"),
        Country(3, "AE", "الإمارات", "United Arab Emirates"),
        Country(4, "JO", "الأردن", "Jordan")
    ];

    private static Country Country(int number, string code, string ar, string en) => new()
    {
        Id = Guid.Parse($"11111111-0000-0000-0000-{number:D12}"), Code = code, NameAr = ar, NameEn = en,
        CreatedAt = SeedIds.CreatedAt
    };
}
