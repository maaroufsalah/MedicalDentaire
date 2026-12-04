using System.Runtime.CompilerServices;
using MedicalDentaire.Application.Abstractions;
using Microsoft.Extensions.Configuration;

namespace MedicalDentaire.Infrastructure.Storage;

/// <summary>
/// Files on local disk under <c>Storage:Root</c> (/opt/medicaldentaire/storage on the VPS, mounted in the API container;
/// outside any folder Nginx serves, so a file is only reachable through the API and its checks).
/// </summary>
internal sealed class LocalFileStorage(IConfiguration configuration) : IFileStorage
{
    private string Root => Path.GetFullPath(configuration["Storage:Root"] ?? "storage") + Path.DirectorySeparatorChar;

    public async Task SaveAsync(string key, Stream content, CancellationToken cancellationToken)
    {
        var path = Resolve(key) ?? throw new ArgumentException("Invalid storage key.", nameof(key));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // Write aside then move: a reader never sees half a file, an archived PDF is never left truncated.
        var temp = $"{path}.{Guid.NewGuid():N}.part";
        await using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await content.CopyToAsync(file, cancellationToken);
        }

        // Never overwrite: keys are unique, and an archived document must not be replaced by a second rendering.
        try
        {
            File.Move(temp, path, overwrite: false);
        }
        catch (IOException)
        {
            File.Delete(temp);
            throw;
        }
    }

    public Task<Stream?> OpenAsync(string key, CancellationToken cancellationToken)
    {
        var path = Resolve(key);
        return Task.FromResult<Stream?>(path is not null && File.Exists(path) ? File.OpenRead(path) : null);
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        var path = Resolve(key);
        if (path is not null && File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    public async IAsyncEnumerable<string> ListOlderThanAsync(string prefix, DateTime olderThan, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var folder = Resolve(prefix);
        if (folder is null || !Directory.Exists(folder)) yield break;
        foreach (var path in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (File.GetLastWriteTimeUtc(path) < olderThan) yield return Path.GetRelativePath(Root, path).Replace(Path.DirectorySeparatorChar, '/');
        }

        await Task.CompletedTask;
    }

    /// <summary>The absolute path of a key, or null when it would leave the root (« .. », absolute path).</summary>
    private string? Resolve(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || Path.IsPathRooted(key)) return null;
        var path = Path.GetFullPath(Path.Combine(Root, key));
        return path.StartsWith(Root, StringComparison.Ordinal) ? path : null;
    }
}
