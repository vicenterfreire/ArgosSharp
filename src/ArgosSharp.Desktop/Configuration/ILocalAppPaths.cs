namespace ArgosSharp.Desktop.Configuration;

/// <summary>
/// Resolves the local-first file layout under
/// <c>%LocalAppData%\ArgosSharp</c>.
/// </summary>
public interface ILocalAppPaths
{
    string RootDirectory { get; }

    string DataDirectory { get; }

    string ArtifactsDirectory { get; }

    string LogsDirectory { get; }

    string DatabasePath { get; }

    void EnsureDirectories();

    /// <summary>
    /// Resolves a relative artifact storage key to a full path inside the
    /// artifacts root. Rooted keys and traversal are rejected.
    /// </summary>
    string ResolveArtifactPath(string storageKey);

    /// <summary>
    /// Resolves the directory that should be opened for a job execution.
    /// </summary>
    string ResolveExecutionDirectory(int jobId, int executionId, string? storageKey);
}
