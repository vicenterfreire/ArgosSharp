using ArgosSharp.Domain.Entity;
using ArgosSharp.Domain.Enums;
using ArgosSharp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ArgosSharp.Desktop.Workers;

/// <summary>
/// DB-backed queue for the desktop host. The database is the source of truth:
/// <c>Enqueued</c> rows survive shutdown and are claimed by polling workers.
/// </summary>
public sealed class LocalJobExecutionQueue(IServiceScopeFactory scopeFactory) : ILocalJobExecutionQueue
{
    public const string InterruptedMessage = "Execução interrompida no meio do processo.";

    private static readonly TimeSpan IdleDelay = TimeSpan.FromMilliseconds(400);

    // Two workers share this instance. Serializing claims is sufficient to
    // prevent duplicate processing in a single desktop process.
    private readonly SemaphoreSlim _claimLock = new(1, 1);

    /// <summary>
    /// No-op: <see cref="CreateJobExecutionUseCase"/> persists the execution
    /// and flips it to Enqueued after this call.
    /// </summary>
    public Task EnqueueAsync(JobExecution job) => Task.CompletedTask;

    public async Task<JobExecution> DequeueAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            JobExecution? claimed = null;

            await _claimLock.WaitAsync(cancellationToken);
            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ArgosDbContext>();

                claimed = await db.JobExecutions
                    .Where(x => x.JobStatus == JobStatusEnum.Enqueued)
                    .OrderBy(x => x.Id)
                    .FirstOrDefaultAsync(cancellationToken);

                if (claimed is not null)
                {
                    claimed.StartProcessing();
                    await db.SaveChangesAsync(cancellationToken);
                    db.Entry(claimed).State = EntityState.Detached;
                }
            }
            finally
            {
                _claimLock.Release();
            }

            if (claimed is not null)
            {
                return claimed;
            }

            await Task.Delay(IdleDelay, cancellationToken);
        }
    }

    public async Task<int> RecoverOnStartupAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ArgosDbContext>();

        var interrupted = await db.JobExecutions
            .Where(x => x.JobStatus == JobStatusEnum.Processing)
            .ToListAsync(cancellationToken);

        foreach (var execution in interrupted)
        {
            execution.FailProcessing(InterruptedMessage);
        }

        if (interrupted.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return interrupted.Count;
    }
}
