using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Infrastructure.Persistence.Seed;

// Faculties follow the kind of university, with overrides for specialised ones.
public static class FacultySeed
{
    // Numbers used below are positions in this list, starting at 1.
    private static readonly (string Ar, string En, Discipline Discipline)[] Catalogue =
    [
        ("الطب البشري", "Medicine", Discipline.Medical), // 1
        ("طب الأسنان", "Dentistry", Discipline.Medical), // 2
        ("الصيدلة", "Pharmacy", Discipline.Medical), // 3
        ("العلاج الطبيعي", "Physical Therapy", Discipline.Medical), // 4
        ("الطب البيطري", "Veterinary Medicine", Discipline.Medical), // 5
        ("التمريض", "Nursing", Discipline.Medical), // 6
        ("تكنولوجيا العلوم الصحية التطبيقية", "Applied Health Sciences Technology", Discipline.Medical), // 7
        ("الهندسة", "Engineering", Discipline.Engineering), // 8
        ("الحاسبات والذكاء الاصطناعي", "Computers and Artificial Intelligence", Discipline.Computing), // 9
        ("العلوم", "Science", Discipline.Science), // 10
        ("الزراعة", "Agriculture", Discipline.Science), // 11
        ("التجارة وإدارة الأعمال", "Commerce and Business Administration", Discipline.Business), // 12
        ("الاقتصاد والعلوم السياسية", "Economics and Political Science", Discipline.Business), // 13
        ("الحقوق", "Law", Discipline.Law), // 14
        ("الآداب", "Arts", Discipline.Humanities), // 15
        ("الألسن واللغات", "Al-Alsun (Languages)", Discipline.Humanities), // 16
        ("الإعلام", "Mass Communication", Discipline.Humanities), // 17
        ("التربية", "Education", Discipline.Humanities), // 18
        ("التربية للطفولة المبكرة", "Early Childhood Education", Discipline.Humanities), // 19
        ("التربية النوعية", "Specific Education", Discipline.Humanities), // 20
        ("التربية الرياضية", "Physical Education", Discipline.Humanities), // 21
        ("السياحة والفنادق", "Tourism and Hotels", Discipline.Business), // 22
        ("الآثار", "Archaeology", Discipline.Humanities), // 23
        ("الفنون الجميلة", "Fine Arts", Discipline.Humanities), // 24
        ("الفنون التطبيقية", "Applied Arts", Discipline.Engineering), // 25
        ("الخدمة الاجتماعية", "Social Work", Discipline.Humanities), // 26
        ("دار العلوم", "Dar Al-Uloom", Discipline.Humanities), // 27
        ("تكنولوجيا الصناعة والطاقة", "Industry and Energy Technology", Discipline.Engineering), // 28
        ("تكنولوجيا المعلومات", "Information Technology", Discipline.Computing), // 29
        ("الشريعة والقانون", "Sharia and Law", Discipline.Law), // 30
        ("أصول الدين", "Islamic Theology", Discipline.Humanities), // 31
        ("اللغة العربية", "Arabic Language", Discipline.Humanities), // 32
        ("الدراسات الإسلامية والعربية", "Islamic and Arabic Studies", Discipline.Humanities), // 33
        ("الدعوة الإسلامية", "Islamic Call", Discipline.Humanities), // 34
        ("اللغات والترجمة", "Languages and Translation", Discipline.Humanities), // 35
        ("النقل الدولي واللوجستيات", "International Transport and Logistics", Discipline.Business), // 36
        ("النقل البحري والتكنولوجيا", "Maritime Transport and Technology", Discipline.Engineering), // 37
        ("كلية أخرى", "Other faculty", Discipline.General), // 38
    ];

    private static readonly Dictionary<UniversityType, int[]> ByType = new()
    {
        [UniversityType.Public] = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 38],
        [UniversityType.Private] = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 13, 14, 16, 17, 22, 23, 24, 25, 38],
        [UniversityType.National] = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 22, 24, 25, 38],
        [UniversityType.Technological] = [28, 29, 7, 38],
        [UniversityType.International] = [1, 2, 3, 8, 9, 10, 12, 13, 14, 16, 17, 15, 25, 38],
    };

    private static readonly Dictionary<string, int[]> Specialised = new()
    {
        ["Al-Azhar University"] = [1, 2, 3, 8, 10, 11, 12, 18, 17, 30, 31, 32, 33, 34, 35, 38],
        ["Sadat Academy for Management Sciences"] = [12, 9, 38],
        ["Egyptian E-Learning University (EELU)"] = [9, 12, 38],
        ["Egypt University of Informatics"] = [9, 8, 12, 38],
        ["Arab Academy for Science, Technology and Maritime Transport (AASTMT)"] = [8, 9, 1, 2, 3, 12, 14, 16, 36, 37, 38],
        ["Arab Open University"] = [9, 12, 16, 18, 38],
        ["Senghor University"] = [38],
    };

    public static Faculty[] Faculties => UniversitySeed.Rows
        .SelectMany((u, index) => (Specialised.GetValueOrDefault(u.En) ?? ByType[u.Type]).Select(number =>
        {
            var faculty = Catalogue[number - 1];
            return new Faculty
            {
                Id = SeedIds.Faculty(index + 1, number), UniversityId = SeedIds.University(index + 1),
                NameAr = faculty.Ar, NameEn = faculty.En, Discipline = faculty.Discipline, CreatedAt = SeedIds.CreatedAt
            };
        }))
        .ToArray();
}
