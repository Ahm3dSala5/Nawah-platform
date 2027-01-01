namespace FinalQ.Application.Abstractions;

public interface ISlideExtractor
{
    // One string per slide or page.
    Task<List<string>> ExtractAsync(Stream content, string extension, CancellationToken ct = default);
}
