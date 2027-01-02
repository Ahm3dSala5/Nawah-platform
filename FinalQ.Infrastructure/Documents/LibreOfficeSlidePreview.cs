using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using FinalQ.Application.Abstractions;

namespace FinalQ.Infrastructure.Documents;

// Renders presentations with LibreOffice and keeps the result next to the uploaded file.
public class LibreOfficeSlidePreview(IFileStorage storage, IConfiguration config,
    ILogger<LibreOfficeSlidePreview> logger) : ISlidePreview
{
    // Hidden slides are exported too, so page numbers match the extracted slide numbers.
    private const string Filter =
        "pdf:impress_pdf_Export:{\"ExportHiddenSlides\":{\"type\":\"boolean\",\"value\":\"true\"}}";

    // An uploaded file must not run macros or make the server fetch the links inside it.
    private const string Settings = """
        <?xml version="1.0" encoding="UTF-8"?>
        <oor:items xmlns:oor="http://openoffice.org/2001/registry">
          <item oor:path="/org.openoffice.Office.Common/Security/Scripting"><prop oor:name="DisableMacrosExecution" oor:op="fuse"><value>true</value></prop></item>
          <item oor:path="/org.openoffice.Office.Common/Security/Scripting"><prop oor:name="BlockUntrustedRefererLinks" oor:op="fuse"><value>true</value></prop></item>
        </oor:items>
        """;

    // LibreOffice runs one conversion at a time per profile.
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<Stream?> PdfAsync(string key, CancellationToken ct = default)
    {
        var cached = key + ".preview.pdf";
        if (storage.Exists(cached)) return storage.OpenRead(cached);

        await _gate.WaitAsync(ct);
        try
        {
            if (storage.Exists(cached)) return storage.OpenRead(cached);
            var work = Directory.CreateTempSubdirectory("finalq-preview-");
            try
            {
                var input = Path.Combine(work.FullName, "slides" + Path.GetExtension(key));
                await using (var source = storage.OpenRead(key))
                await using (var copy = File.Create(input))
                    await source.CopyToAsync(copy, ct);

                var output = Path.Combine(work.FullName, "slides.pdf");
                if (!await ConvertAsync(input, work.FullName, ct) || !File.Exists(output)) return null;
                await using (var pdf = File.OpenRead(output))
                    await storage.PutAsync(cached, pdf, ct);
                return storage.OpenRead(cached);
            }
            finally { work.Delete(recursive: true); }
        }
        finally { _gate.Release(); }
    }

    private async Task<bool> ConvertAsync(string input, string folder, CancellationToken ct)
    {
        var profile = Path.Combine(folder, "profile");
        Directory.CreateDirectory(Path.Combine(profile, "user"));
        await File.WriteAllTextAsync(Path.Combine(profile, "user", "registrymodifications.xcu"), Settings, ct);

        var start = new ProcessStartInfo(Executable())
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (var argument in new[]
                 {
                     "--headless", "--norestore", "-env:UserInstallation=" + new Uri(profile).AbsoluteUri,
                     "--convert-to", Filter, "--outdir", folder, input
                 })
            start.ArgumentList.Add(argument);

        try
        {
            using var process = Process.Start(start)!;
            var messages = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
            var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limit.CancelAfter(TimeSpan.FromMinutes(2));
            try { await process.WaitForExitAsync(limit.Token); }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
                ct.ThrowIfCancellationRequested();
                logger.LogWarning("LibreOffice took too long to render a presentation.");
                return false;
            }
            if (process.ExitCode == 0) return true;
            logger.LogWarning("LibreOffice failed: {Output} {Error}", await messages, await errors);
            return false;
        }
        catch (Win32Exception error)
        {
            logger.LogWarning(error,
                "LibreOffice was not found. Install it or set Preview:LibreOfficePath to show presentation slides.");
            return false;
        }
    }

    private string Executable()
    {
        var configured = config["Preview:LibreOfficePath"];
        if (!string.IsNullOrWhiteSpace(configured)) return configured;
        const string windows = @"C:\Program Files\LibreOffice\program\soffice.com";
        return OperatingSystem.IsWindows() && File.Exists(windows) ? windows : "soffice";
    }
}
