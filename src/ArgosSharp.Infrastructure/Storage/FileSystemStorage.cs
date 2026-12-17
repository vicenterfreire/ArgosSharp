using ArgosSharp.Application.Interfaces.Storage;
using ArgosSharp.Domain.ValueObjects;

namespace ArgosSharp.Infrastructure.Storage;

internal class FileSystemStorage : IArtifactStorage
{
    private static readonly string BasePath = Path.GetFullPath(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ArgosSharp", "artifacts"));

    public async Task<ArtifactStorageResult> UploadAsync(
        Stream content,
        string storagePath,
        string contentType,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(storagePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);

        var storageKey = NormalizeStorageKey(storagePath);
        var fullPath = ResolveFullPath(storageKey);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var output = new FileStream(
            fullPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);

        await content.CopyToAsync(output, cancellationToken).ConfigureAwait(false);
        await output.FlushAsync(cancellationToken).ConfigureAwait(false);

        return new ArtifactStorageResult(
            StorageKey: storageKey,
            Size: output.Length,
            ContentType: contentType
        );
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storageKey);
        cancellationToken.ThrowIfCancellationRequested();

        var fullPath = ResolveFullPath(NormalizeStorageKey(storageKey));
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private static string ResolveFullPath(string normalizedStorageKey)
    {
        if (string.IsNullOrWhiteSpace(normalizedStorageKey))
        {
            throw new ArgumentException("Storage path is invalid.", nameof(normalizedStorageKey));
        }

        if (Path.IsPathRooted(normalizedStorageKey))
        {
            throw new ArgumentException("Storage path must be relative.", nameof(normalizedStorageKey));
        }

        var combined = Path.Combine(BasePath, normalizedStorageKey.Replace('/', Path.DirectorySeparatorChar));
        var fullPath = Path.GetFullPath(combined);
        var basePathWithSeparator = BasePath.EndsWith(Path.DirectorySeparatorChar)
            ? BasePath
            : BasePath + Path.DirectorySeparatorChar;

        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!fullPath.StartsWith(basePathWithSeparator, comparison) &&
            !string.Equals(fullPath, BasePath, comparison))
        {
            throw new ArgumentException("Storage path escapes the configured storage root.", nameof(normalizedStorageKey));
        }

        return fullPath;
    }

    private static string NormalizeStorageKey(string storagePath)
    {
        var normalized = storagePath.Trim().Replace('\\', '/').TrimStart('/');
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("Storage path is invalid.", nameof(storagePath));
        }

        var segments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0 || segments.Any(segment => segment is "." or ".."))
        {
            throw new ArgumentException("Storage path is invalid.", nameof(storagePath));
        }

        return string.Join('/', segments);
    }
}
