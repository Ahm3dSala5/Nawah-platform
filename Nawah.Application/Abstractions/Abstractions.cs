using Nawah.Domain.Entities;

namespace Nawah.Application.Abstractions;

public interface IGenericRepository<T> where T : BaseEntity
{
    IQueryable<T> Query();
    Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(T entity, CancellationToken ct = default);
    void Remove(T entity);
}

public interface IUnitOfWork
{
    IGenericRepository<T> Repository<T>() where T : BaseEntity;
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface IPasswordService
{
    string Hash(User user, string password);
    bool Verify(User user, string password);
}

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateAccessToken(User user);
    string CreateSecret();
    string HashSecret(string secret);
}

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default);
}

public interface IFileStorage
{
    Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default);
    Stream OpenRead(string key);
    void Delete(string key);
}

public interface ISlideExtractor
{
    // One string per slide or page.
    Task<List<string>> ExtractAsync(Stream content, string extension, CancellationToken ct = default);
}

public record AiTurn(string Role, string Text);
public record AiImage(string MediaType, byte[] Data);

public interface IAiClient
{
    Task<string> CompleteAsync(string system, IReadOnlyList<AiTurn> turns, AiImage? image = null,
        int maxTokens = 4096, CancellationToken ct = default);
}

public interface IJobQueue
{
    ValueTask EnqueueAsync(Guid jobId, CancellationToken ct = default);
    IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken ct);
}
