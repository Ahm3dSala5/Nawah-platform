namespace FinalQ.Application.Abstractions;

public interface IFileStorage
{
    Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default);
    // For files derived from a stored one; Delete removes them together with their source.
    Task PutAsync(string key, Stream content, CancellationToken ct = default);
    bool Exists(string key);
    Stream OpenRead(string key);
    void Delete(string key);
}
