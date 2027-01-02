namespace FinalQ.Application.Abstractions;

public interface ISlidePreview
{
    // A PDF of the stored presentation with one page per slide, or null when this server cannot render it.
    Task<Stream?> PdfAsync(string key, CancellationToken ct = default);
}
