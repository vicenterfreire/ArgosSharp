namespace ArgosSharp.Desktop.Shared;

/// <summary>
/// UI-facing boundary. The Blazor components never touch repositories,
/// DbContext or infrastructure types directly.
/// </summary>
public interface IDesktopFacade
{
    Task<IReadOnlyList<string>> GetAvailableSourcesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<JobView>> GetJobsAsync(CancellationToken cancellationToken = default);

    Task<JobView> CreateJobAsync(JobInput input, CancellationToken cancellationToken = default);

    Task<JobExecutionView> StartExecutionAsync(int jobId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<JobExecutionView>> GetExecutionsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ArtifactView>> GetArtifactsAsync(int executionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Opens the local artifact folder for an execution and returns the path.
    /// </summary>
    Task<string> OpenArtifactsFolderAsync(int executionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Opens a single artifact file with the Windows default application and returns its path.
    /// </summary>
    Task<string> OpenArtifactAsync(int artifactId, CancellationToken cancellationToken = default);
}
