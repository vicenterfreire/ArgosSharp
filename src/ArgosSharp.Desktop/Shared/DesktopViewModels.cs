namespace ArgosSharp.Desktop.Shared;

public sealed record JobView(
    int Id,
    string Name,
    string JobType,
    string Query,
    IReadOnlyList<string> Sources,
    int Depth,
    string Priority,
    bool Enabled,
    string CreatedAt);

public sealed record JobExecutionView(
    int Id,
    int JobId,
    string JobName,
    string Status,
    string CreatedAt,
    string? QueuedAt,
    string? StartedAt,
    string? FinishedAt,
    string? Error,
    int ArtifactCount);

public sealed record ArtifactView(
    int Id,
    int JobExecutionId,
    string FileName,
    string ContentType,
    long Size,
    string StoragePath);

public sealed record JobInput(
    string Name,
    string JobType,
    string Query,
    IReadOnlyList<string> Sources,
    int Depth,
    string Priority,
    bool Enabled);
