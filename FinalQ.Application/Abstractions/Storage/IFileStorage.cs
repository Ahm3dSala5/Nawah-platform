namespace FinalQ.Application.Abstractions;

public interface IFileStorage
{
    Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default);
    Stream OpenRead(string key);
    void Delete(string key);
}
