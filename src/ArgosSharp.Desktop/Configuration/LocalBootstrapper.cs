using ArgosSharp.Desktop.Workers;
using ArgosSharp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ArgosSharp.Desktop.Configuration;

/// <summary>
/// First-start bootstrap: creates the local directories, creates the SQLite
/// schema and recovers executions interrupted by a previous process.
/// </summary>
public sealed class LocalBootstrapper(
    ILocalAppPaths paths,
    ILocalJobExecutionQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<LocalBootstrapper> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        paths.EnsureDirectories();

        using (var scope = scopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ArgosDbContext>();
            await db.Database.EnsureCreatedAsync(cancellationToken);
        }

        var recovered = await queue.RecoverOnStartupAsync(cancellationToken);
        if (recovered > 0)
        {
            logger.LogWarning("{Count} execução(ões) interrompida(s) foi(ram) marcada(s) como Failed.", recovered);
        }

        logger.LogInformation("ArgosSharp Desktop pronto. DB: {DatabasePath}", paths.DatabasePath);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
