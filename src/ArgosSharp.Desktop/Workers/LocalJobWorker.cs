using ArgosSharp.Application.Services.JobProcessor;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ArgosSharp.Desktop.Workers;

/// <summary>
/// Runs two durable-queue consumers inside the desktop process.
/// </summary>
public sealed class LocalJobWorker(
    ILocalJobExecutionQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<LocalJobWorker> logger) : BackgroundService
{
    private const int ConsumerCount = 2;

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumers = Enumerable.Range(0, ConsumerCount)
            .Select(_ => ConsumeAsync(stoppingToken));

        return Task.WhenAll(consumers);
    }

    private async Task ConsumeAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var execution = await queue.DequeueAsync(stoppingToken);

                using var scope = scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<IJobProcessorService>();

                await processor.ProcessJobAsync(execution);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Falha ao processar execução local; o worker continuará ativo.");

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}
