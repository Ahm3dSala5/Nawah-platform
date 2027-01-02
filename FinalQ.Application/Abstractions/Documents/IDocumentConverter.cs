namespace FinalQ.Application.Abstractions;

public interface IDocumentConverter
{
    // The stored file as "pdf", "pptx" or "txt", or null when this server cannot convert it.
    Task<Stream?> ConvertAsync(string key, string format, CancellationToken ct = default);
}
