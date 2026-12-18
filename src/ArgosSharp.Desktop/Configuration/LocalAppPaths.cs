using System.Globalization;
using System.IO;

namespace ArgosSharp.Desktop.Configuration;

/// <inheritdoc />
public sealed class LocalAppPaths : ILocalAppPaths
{
    public LocalAppPaths()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localAppData))
        {
            localAppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "Local");
        }

        RootDirectory = Path.GetFullPath(Path.Combine(localAppData, "ArgosSharp"));
        DataDirectory = Path.Combine(RootDirectory, "data");
        ArtifactsDirectory = Path.Combine(RootDirectory, "artifacts");
        LogsDirectory = Path.Combine(RootDirectory, "logs");
        DatabasePath = Path.Combine(DataDirectory, "argos.db");
    }

    public string RootDirectory { get; }

    public string DataDirectory { get; }

    public string ArtifactsDirectory { get; }

    public string LogsDirectory { get; }

    public string DatabasePath { get; }

    public void EnsureDirectories()
    {
        Directory.CreateDirectory(RootDirectory);
        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(ArtifactsDirectory);
        Directory.CreateDirectory(LogsDirectory);
    }

    public string ResolveArtifactPath(string storageKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storageKey);

        if (Path.IsPathRooted(storageKey))
        {
            throw new ArgumentException("Artifact storage key must be relative.", nameof(storageKey));
        }

        var normalized = storageKey.Trim().Replace('\\', '/');
        var segments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length == 0 ||
            segments.Any(segment => segment is "." or ".." || segment.Contains(':')))
        {
            throw new ArgumentException("Invalid artifact storage key.", nameof(storageKey));
        }

        var combined = Path.GetFullPath(Path.Combine(
            ArtifactsDirectory,
            string.Join(Path.DirectorySeparatorChar, segments)));

        EnsureInsideArtifactsRoot(combined);
        return combined;
    }

    public string ResolveExecutionDirectory(int jobId, int executionId, string? storageKey)
    {
        if (!string.IsNullOrWhiteSpace(storageKey))
        {
            var artifactPath = ResolveArtifactPath(storageKey);
            return Path.GetDirectoryName(artifactPath) ?? ArtifactsDirectory;
        }

        // Fallback for executions that have not produced an artifact yet.
        var fallback = Path.GetFullPath(Path.Combine(
            ArtifactsDirectory,
            "jobs",
            jobId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            "executions",
            executionId.ToString(System.Globalization.CultureInfo.InvariantCulture)));

        EnsureInsideArtifactsRoot(fallback);
        Directory.CreateDirectory(fallback);
        return fallback;
    }

    private void EnsureInsideArtifactsRoot(string fullPath)
    {
        var rootWithSeparator = ArtifactsDirectory.EndsWith(Path.DirectorySeparatorChar)
            ? ArtifactsDirectory
            : ArtifactsDirectory + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(fullPath, ArtifactsDirectory, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Artifact path escapes the local artifacts root.", nameof(fullPath));
        }
    }
}
