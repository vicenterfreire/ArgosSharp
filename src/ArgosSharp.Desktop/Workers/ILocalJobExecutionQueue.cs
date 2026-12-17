using ArgosSharp.Application.Services.JobExecutionQueue;

namespace ArgosSharp.Desktop.Workers;

/// <summary>
/// Desktop queue port. The execution is already persisted as
/// <c>Enqueued</c> by the use case; local enqueueing therefore only needs to
/// expose durable claim/recovery behavior.
/// </summary>
public interface ILocalJobExecutionQueue : IJobExecutionQueue
{
    /// <summary>
    /// Marks executions left in <c>Processing</c> by a previous process as
    /// failed before workers start.
    /// </summary>
    Task<int> RecoverOnStartupAsync(CancellationToken cancellationToken);
}
