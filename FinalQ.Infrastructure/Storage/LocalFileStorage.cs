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

    public Stream OpenRead(string key) => File.OpenRead(Path.Combine(_root, Path.GetFileName(key)));

    public void Delete(string key) => File.Delete(Path.Combine(_root, Path.GetFileName(key)));
}
