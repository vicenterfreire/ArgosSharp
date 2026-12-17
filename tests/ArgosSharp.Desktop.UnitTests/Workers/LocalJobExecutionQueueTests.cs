using ArgosSharp.Desktop.Workers;
using ArgosSharp.Domain.Entity;
using ArgosSharp.Domain.Enums;
using ArgosSharp.Domain.ValueObjects;
using ArgosSharp.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ArgosSharp.Desktop.UnitTests.Workers;

[TestFixture]
public class LocalJobExecutionQueueTests
{
    private SqliteConnection _connection = null!;
    private ServiceProvider _provider = null!;

    [SetUp]
    public void SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var services = new ServiceCollection();
        services.AddDbContext<ArgosDbContext>(options => options.UseSqlite(_connection));
        services.AddSingleton<ILocalJobExecutionQueue, LocalJobExecutionQueue>();

        _provider = services.BuildServiceProvider();

        using var scope = _provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ArgosDbContext>().Database.EnsureCreated();
    }

    [TearDown]
    public void TearDown()
    {
        _provider.Dispose();
        _connection.Dispose();
    }

    [Test]
    public async Task RecoverOnStartupAsync_WhenProcessingExists_ShouldMarkItFailed()
    {
        await AddExecutionAsync(JobStatusEnum.Processing);

        var queue = _provider.GetRequiredService<ILocalJobExecutionQueue>();
        var recovered = await queue.RecoverOnStartupAsync(CancellationToken.None);

        recovered.Should().Be(1);
        var stored = await LoadSingleAsync();
        stored.JobStatus.Should().Be(JobStatusEnum.Failed);
        stored.Error.Should().Be(LocalJobExecutionQueue.InterruptedMessage);
        stored.FinishedAt.Should().NotBeNull();
    }

    [Test]
    public async Task DequeueAsync_WhenEnqueuedExists_ShouldClaimItAsProcessing()
    {
        await AddExecutionAsync(JobStatusEnum.Enqueued);

        var queue = _provider.GetRequiredService<ILocalJobExecutionQueue>();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var claimed = await queue.DequeueAsync(cts.Token);

        claimed.JobStatus.Should().Be(JobStatusEnum.Processing);
        claimed.StartedAt.Should().NotBeNull();

        var stored = await LoadSingleAsync();
        stored.JobStatus.Should().Be(JobStatusEnum.Processing);
        stored.StartedAt.Should().NotBeNull();
    }

    private async Task AddExecutionAsync(JobStatusEnum status)
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ArgosDbContext>();

        db.JobExecutions.Add(new JobExecution(
            1,
            status,
            new JobParameters("alagamento", ["caraguatatuba"], 1)));

        await db.SaveChangesAsync();
    }

    private async Task<JobExecution> LoadSingleAsync()
    {
        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ArgosDbContext>();

        return await db.JobExecutions.SingleAsync();
    }
}
