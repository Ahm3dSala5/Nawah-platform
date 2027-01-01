namespace FinalQ.Infrastructure.Persistence.Seed;

// Fixed ids and dates so that the model stays stable between migrations.
internal static class SeedIds
{
    public static readonly DateTime CreatedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    public static readonly Guid Egypt = Guid.Parse("11111111-0000-0000-0000-000000000001");

    public static Guid University(int number) => Guid.Parse($"22222222-0000-0000-0000-{number:D12}");

    public static Guid Faculty(int university, int faculty) =>
        Guid.Parse($"33333333-0000-0000-{university:D4}-{faculty:D12}");
}
