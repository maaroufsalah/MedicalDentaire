using MedicalDentaire.Application.Abstractions;
using Microsoft.Extensions.Configuration;

namespace MedicalDentaire.Infrastructure.Storage;

/// <summary>Files on local disk under Storage:Root (a mounted volume in production). Keys are random, never user input.</summary>
internal sealed class LocalFileStorage(IConfiguration configuration) : IFileStorage
{
    private string Root => Path.GetFullPath(configuration["Storage:Root"] ?? "storage");

    public async Task<string> SaveAsync(Stream content, string fileName, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension.Length > 10) extension = "";
        var key = $"{DateTime.UtcNow:yyyy/MM}/{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(Root, key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var file = File.Create(path);
        await content.CopyToAsync(file, cancellationToken);
        return key;
    }

    public Task<Stream?> OpenAsync(string key, CancellationToken cancellationToken)
    {
        var path = Path.GetFullPath(Path.Combine(Root, key));
        if (!path.StartsWith(Root, StringComparison.Ordinal) || !File.Exists(path)) return Task.FromResult<Stream?>(null);
        return Task.FromResult<Stream?>(File.OpenRead(path));
    }
}
