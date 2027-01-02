using FinalQ.Application.Abstractions;

namespace FinalQ.Application.Lectures;

// One text per slide, numbered the way the original file is shown: slide by slide or page by page.
public class SlideReader(IFileStorage storage, ISlideExtractor extractor, IDocumentConverter converter)
{
    private const string NeedsConverter = "This server needs LibreOffice to read this file type.";

    public async Task<List<string>> ReadAsync(string key, CancellationToken ct)
    {
        var extension = Path.GetExtension(key).ToLowerInvariant();
        switch (extension)
        {
            case ".pdf" or ".pptx" or ".png" or ".jpg" or ".jpeg":
                return await ExtractAsync(storage.OpenRead(key), extension, ct);
            case ".ppt" or ".odp":
                var presentation = await converter.ConvertAsync(key, "pptx", ct)
                    ?? throw new InvalidDataException(NeedsConverter);
                return await ExtractAsync(presentation, ".pptx", ct);
        }

        // Documents: the pages come from the rendered file, the words from the document itself,
        // because text read back from a PDF loses the order of right-to-left languages.
        var plain = extension is ".docx" or ".txt";
        var rendered = await converter.ConvertAsync(key, "pdf", ct);
        if (rendered is null)
            return plain ? await ExtractAsync(storage.OpenRead(key), extension, ct)
                : throw new InvalidDataException(NeedsConverter);
        var pages = await ExtractAsync(rendered, ".pdf", ct);

        var source = plain ? storage.OpenRead(key)
            : await converter.ConvertAsync(key, "txt", ct) ?? throw new InvalidDataException(NeedsConverter);
        var words = await ExtractAsync(source, plain ? extension : ".txt", ct);
        return SplitByPages(words.SelectMany(w => w.Split('\n')), pages);
    }

    private async Task<List<string>> ExtractAsync(Stream content, string extension, CancellationToken ct)
    {
        await using (content)
            return await extractor.ExtractAsync(content, extension, ct);
    }

    // Each line goes to the page that holds the same share of the document's letters.
    private static List<string> SplitByPages(IEnumerable<string> text, List<string> pages)
    {
        static int Letters(string s) => s.Count(char.IsLetterOrDigit);

        var lines = text.Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        var result = pages.Select(_ => new List<string>()).ToList();
        double allLetters = Math.Max(1, pages.Sum(Letters)), allText = Math.Max(1, lines.Sum(Letters));
        double before = 0, covered = pages.Count > 0 ? Letters(pages[0]) : 0;
        var page = 0;
        foreach (var line in lines)
        {
            var middle = (before + Letters(line) / 2.0) / allText;
            while (page < pages.Count - 1 && middle > covered / allLetters) covered += Letters(pages[++page]);
            if (pages.Count > 0) result[page].Add(line);
            before += Letters(line);
        }
        return result.Select(p => string.Join('\n', p)).ToList();
    }
}
