using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using FinalQ.Application.Abstractions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace FinalQ.Infrastructure.Documents;

public class SlideExtractor : ISlideExtractor
{
    private const int ChunkChars = 1500;
    private const long MaxXmlBytes = 20 * 1024 * 1024;

    private static readonly XNamespace Drawing = "http://schemas.openxmlformats.org/drawingml/2006/main";
    private static readonly XNamespace Presentation = "http://schemas.openxmlformats.org/presentationml/2006/main";
    private static readonly XNamespace Word = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace Relations =
        "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    public async Task<List<string>> ExtractAsync(Stream content, string extension, CancellationToken ct = default) =>
        extension switch
        {
            ".pdf" => Pdf(content, ct),
            ".pptx" => Pptx(content, ct),
            ".docx" => Chunk(Docx(content)),
            ".txt" => Chunk((await new StreamReader(content).ReadToEndAsync(ct)).Split('\n')),
            // An image is a single slide that the AI reads directly.
            ".png" or ".jpg" or ".jpeg" => [""],
            _ => throw new InvalidDataException("Unsupported file type.")
        };

    private static List<string> Pdf(Stream content, CancellationToken ct)
    {
        using var document = PdfDocument.Open(content);
        var pages = new List<string>();
        foreach (var page in document.GetPages())
        {
            ct.ThrowIfCancellationRequested();
            pages.Add(ContentOrderTextExtractor.GetText(page).Trim());
        }
        return pages;
    }

    // Slide order comes from the presentation, not from the file names.
    private static List<string> Pptx(Stream content, CancellationToken ct)
    {
        using var zip = new ZipArchive(content, ZipArchiveMode.Read);
        var targets = Load(zip, "ppt/_rels/presentation.xml.rels").Root!.Elements()
            .ToDictionary(e => (string)e.Attribute("Id")!, e => (string)e.Attribute("Target")!);
        var slides = new List<string>();
        foreach (var id in Load(zip, "ppt/presentation.xml").Descendants(Presentation + "sldId"))
        {
            ct.ThrowIfCancellationRequested();
            var target = targets[(string)id.Attribute(Relations + "id")!];
            var path = target.StartsWith('/') ? target[1..] : "ppt/" + target;
            var lines = Load(zip, path).Descendants(Drawing + "p")
                .Select(p => string.Concat(p.Descendants(Drawing + "t").Select(t => t.Value)))
                .Where(line => !string.IsNullOrWhiteSpace(line));
            slides.Add(string.Join('\n', lines));
        }
        return slides;
    }

    private static IEnumerable<string> Docx(Stream content)
    {
        using var zip = new ZipArchive(content, ZipArchiveMode.Read);
        return Load(zip, "word/document.xml").Descendants(Word + "p")
            .Select(p => string.Concat(p.Descendants(Word + "t").Select(t => t.Value)))
            .ToList();
    }

    private static XDocument Load(ZipArchive zip, string path)
    {
        var entry = zip.GetEntry(path) ?? throw new InvalidDataException($"Missing {path}.");
        if (entry.Length > MaxXmlBytes) throw new InvalidDataException("Document is too large.");
        using var stream = entry.Open();
        return XDocument.Load(stream);
    }

    // Documents without slides are split into readable sections.
    private static List<string> Chunk(IEnumerable<string> lines)
    {
        var chunks = new List<string>();
        var current = new StringBuilder();
        foreach (var line in lines.Select(l => l.Trim()).Where(l => l.Length > 0))
        {
            if (current.Length > 0 && current.Length + line.Length > ChunkChars)
            {
                chunks.Add(current.ToString().Trim());
                current.Clear();
            }
            current.AppendLine(line);
        }
        if (current.Length > 0) chunks.Add(current.ToString().Trim());
        return chunks;
    }
}
