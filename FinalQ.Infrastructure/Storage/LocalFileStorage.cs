using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using FinalQ.Application.Abstractions;

namespace FinalQ.Infrastructure.Storage;

public class LocalFileStorage(IConfiguration config, IHostEnvironment env) : IFileStorage
{
    private readonly string _root = Path.GetFullPath(
        Path.Combine(env.ContentRootPath, config["Storage:Path"] ?? "App_Data/uploads"));

    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_root);
        var key = $"{Guid.NewGuid():N}{extension}";
        await using var file = File.Create(Path.Combine(_root, key));
        await content.CopyToAsync(file, ct);
        return key;
    }

    // Written beside the target and then moved, so a half-written file is never read.
    public async Task PutAsync(string key, Stream content, CancellationToken ct = default)
    {
        var partial = PathOf(key) + ".partial";
        await using (var file = File.Create(partial))
            await content.CopyToAsync(file, ct);
        File.Move(partial, PathOf(key), overwrite: true);
    }

    public bool Exists(string key) => File.Exists(PathOf(key));

    public Stream OpenRead(string key) => File.OpenRead(PathOf(key));

    public void Delete(string key)
    {
        File.Delete(PathOf(key));
        foreach (var format in new[] { "pdf", "pptx", "txt" })
            File.Delete(PathOf($"{key}.preview.{format}"));
    }

    private string PathOf(string key) => Path.Combine(_root, Path.GetFileName(key));
}
