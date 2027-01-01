using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Infrastructure.Persistence.Seed;

// Fixed ids and dates so that the model stays stable between migrations.
public static class SeedData
{
    private static readonly DateTime CreatedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Egypt = Guid.Parse("11111111-0000-0000-0000-000000000001");

    public static Country[] Countries =>
    [
        Country(1, "EG", "مصر", "Egypt"),
        Country(2, "SA", "السعودية", "Saudi Arabia"),
        Country(3, "AE", "الإمارات", "United Arab Emirates"),
        Country(4, "JO", "الأردن", "Jordan")
    ];

    private static readonly (string Ar, string En)[] UniversityNames =
    [
        ("جامعة القاهرة", "Cairo University"),
        ("جامعة عين شمس", "Ain Shams University"),
        ("جامعة الإسكندرية", "Alexandria University"),
        ("جامعة المنصورة", "Mansoura University"),
        ("الجامعة الأمريكية بالقاهرة", "American University in Cairo (AUC)"),
        ("الجامعة الألمانية بالقاهرة", "German University in Cairo (GUC)"),
    ];

    private static readonly (string Ar, string En, Discipline Discipline)[] FacultyNames =
    [
        ("الحاسبات والذكاء الاصطناعي", "Computers & Artificial Intelligence", Discipline.Computing),
        ("الهندسة", "Engineering", Discipline.Engineering),
        ("الطب", "Medicine", Discipline.Medical),
        ("التجارة وإدارة الأعمال", "Commerce & Business", Discipline.Business),
        ("الصيدلة", "Pharmacy", Discipline.Medical),
        ("العلوم", "Science", Discipline.Science),
        ("الحقوق", "Law", Discipline.Law),
        ("الآداب", "Arts", Discipline.Humanities),
    ];

    public static University[] Universities => UniversityNames.Select((u, i) => new University
    {
        Id = UniversityId(i), CountryId = Egypt, NameAr = u.Ar, NameEn = u.En, IsApproved = true, CreatedAt = CreatedAt
    }).ToArray();

    public static Faculty[] Faculties => Enumerable.Range(0, UniversityNames.Length)
        .SelectMany(u => FacultyNames.Select((f, i) => new Faculty
        {
            Id = Guid.Parse($"33333333-0000-0000-{u + 1:D4}-{i + 1:D12}"), UniversityId = UniversityId(u),
            NameAr = f.Ar, NameEn = f.En, Discipline = f.Discipline, CreatedAt = CreatedAt
        })).ToArray();

    private static Guid UniversityId(int index) => Guid.Parse($"22222222-0000-0000-0000-{index + 1:D12}");

    private static Country Country(int number, string code, string ar, string en) => new()
    {
        Id = Guid.Parse($"11111111-0000-0000-0000-{number:D12}"), Code = code, NameAr = ar, NameEn = en,
        CreatedAt = CreatedAt
    };
}
