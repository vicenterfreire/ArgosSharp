using System.Diagnostics;
using System.IO;
using ArgosSharp.Application.Contracts.JobExecutions;
using ArgosSharp.Application.Contracts.Jobs;
using ArgosSharp.Application.Interfaces.Repositories;
using ArgosSharp.Application.Interfaces.Scrapers;
using ArgosSharp.Desktop.Configuration;
using ArgosSharp.Desktop.Shared;
using ArgosSharp.Domain.Enums;
using ArgosSharp.Domain.ValueObjects;
using ArgosSharp.Application.UseCase.Jobs.CreateJob;
using ArgosSharp.Application.UseCase.Jobs.GetJob;
using ArgosSharp.Application.UseCase.JobsExecution.CreateJobExecution;
using Microsoft.Extensions.DependencyInjection;

namespace ArgosSharp.Desktop.Services;

/// <inheritdoc />
public sealed class DesktopFacade(
    IServiceScopeFactory scopeFactory,
    ILocalAppPaths paths,
    IDesktopLocalizer localizer) : IDesktopFacade
{
    public async Task<IReadOnlyList<string>> GetAvailableSourcesAsync(CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var scrapers = scope.ServiceProvider.GetServices<INewsArticlesScrapers>();

        return scrapers
            .Select(x => x.Name)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<IReadOnlyList<JobView>> GetJobsAsync(CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var useCase = scope.ServiceProvider.GetRequiredService<IGetJobUseCase>();

        var jobs = await useCase.GetJobsAsync();

        return jobs
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(Map)
            .ToList();
    }

    public async Task<JobView> CreateJobAsync(JobInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var jobType = ParseEnum<JobType>(input.JobType, nameof(input.JobType));
        var priority = ParseEnum<JobPriority>(input.Priority, nameof(input.Priority));

        var sources = input.Sources
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var request = new JobRequest
        {
            Name = input.Name.Trim(),
            JobType = jobType,
            Priority = priority,
            Enabled = input.Enabled,
            Parameters = new JobParametersDto
            {
                Query = input.Query.Trim(),
                Sources = sources,
                Depth = input.Depth
            }
        };

        using var scope = scopeFactory.CreateScope();
        var useCase = scope.ServiceProvider.GetRequiredService<ICreateJobUseCase>();
        var job = await useCase.CreateJob(request);

        return Map(job);
    }

    public async Task<JobExecutionView> StartExecutionAsync(int jobId, CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var getJob = scope.ServiceProvider.GetRequiredService<IGetJobUseCase>();
        var createExecution = scope.ServiceProvider.GetRequiredService<ICreateJobExecutionUseCase>();
        var artifacts = scope.ServiceProvider.GetRequiredService<IArtifactRepository>();

        var job = await getJob.GetJobAsync(jobId)
                  ?? throw new InvalidOperationException(localizer.Get("Error.JobNotFound", jobId));

        var request = new CreateJobExecutionRequest
        {
            JobId = jobId,
            Parameters = new JobParameters(job.Parameters.Query, job.Parameters.Sources, job.Parameters.Depth)
        };

        var execution = await createExecution.CreateJobExecution(request);
        var artifactCount = (await artifacts.GetByJobExecutionIdAsync(execution.Id)).Count;

        return new JobExecutionView(
            execution.Id,
            execution.JobId,
            job.Name,
            execution.JobStatus.ToString(),
            Format(execution.CreatedAt),
            Format(execution.QueuedAt),
            Format(execution.StartedAt),
            Format(execution.FinishedAt),
            execution.Error,
            artifactCount);
    }

    public async Task<IReadOnlyList<JobExecutionView>> GetExecutionsAsync(CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var jobRepository = scope.ServiceProvider.GetRequiredService<IJobRepository>();
        var executionRepository = scope.ServiceProvider.GetRequiredService<IJobExecutionRepository>();
        var artifactRepository = scope.ServiceProvider.GetRequiredService<IArtifactRepository>();

        var jobNames = (await jobRepository.GetAllAsync()).ToDictionary(x => x.Id, x => x.Name);
        var executions = await executionRepository.GetAllAsync();

        var result = new List<JobExecutionView>(executions.Count);
        foreach (var execution in executions.OrderByDescending(x => x.CreatedAt))
        {
            var artifacts = await artifactRepository.GetByJobExecutionIdAsync(execution.Id);
            result.Add(new JobExecutionView(
                execution.Id,
                execution.JobId,
                jobNames.TryGetValue(execution.JobId, out var name) ? name : localizer.Get("Label.UnknownJob", execution.JobId),
                execution.JobStatus.ToString(),
                Format(execution.CreatedAt),
                Format(execution.QueuedAt),
                Format(execution.StartedAt),
                Format(execution.FinishedAt),
                execution.Error,
                artifacts.Count));
        }

        return result;
    }

    public async Task<IReadOnlyList<ArtifactView>> GetArtifactsAsync(int executionId, CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var artifacts = scope.ServiceProvider.GetRequiredService<IArtifactRepository>();
        var items = await artifacts.GetByJobExecutionIdAsync(executionId);

        return items
            .OrderBy(x => x.Id)
            .Select(x => new ArtifactView(
                x.Id,
                x.JobExecutionId,
                x.FileName,
                x.ContentType,
                x.Size,
                x.StoragePath))
            .ToList();
    }

    public async Task<string> OpenArtifactsFolderAsync(int executionId, CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var executions = scope.ServiceProvider.GetRequiredService<IJobExecutionRepository>();
        var artifacts = scope.ServiceProvider.GetRequiredService<IArtifactRepository>();

        var execution = await executions.GetAsync(executionId)
                        ?? throw new InvalidOperationException(localizer.Get("Error.ExecutionNotFound", executionId));

        var artifactList = await artifacts.GetByJobExecutionIdAsync(executionId);
        var storageKey = artifactList.FirstOrDefault()?.StoragePath;

        var directory = paths.ResolveExecutionDirectory(execution.JobId, execution.Id, storageKey);
        Directory.CreateDirectory(directory);

        Process.Start(new ProcessStartInfo("explorer.exe", directory)
        {
            UseShellExecute = true
        });

        return directory;
    }

    public async Task<string> OpenArtifactAsync(int artifactId, CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var artifacts = scope.ServiceProvider.GetRequiredService<IArtifactRepository>();

        var artifact = await artifacts.GetByIdAsync(artifactId)
                       ?? throw new InvalidOperationException(localizer.Get("Error.ArtifactNotFound", artifactId));

        var path = paths.ResolveArtifactPath(artifact.StoragePath);
        if (!File.Exists(path))
            throw new FileNotFoundException(localizer.Get("Error.ArtifactFileNotFound"), path);

        Process.Start(new ProcessStartInfo(path)
        {
            UseShellExecute = true
        });

        return path;
    }

    private static JobView Map(ArgosSharp.Domain.Entity.Job job) => new(
        job.Id,
        job.Name,
        job.JobType.ToString(),
        job.Parameters.Query,
        job.Parameters.Sources.ToList(),
        job.Parameters.Depth,
        job.Priority.ToString(),
        job.Enabled,
        Format(job.CreatedAtUtc));

    private TEnum ParseEnum<TEnum>(string value, string parameterName) where TEnum : struct, Enum
    {
        if (!Enum.TryParse(value, ignoreCase: true, out TEnum parsed) || !Enum.IsDefined(parsed))
        {
            throw new ArgumentException(localizer.Get("Error.InvalidValue", parameterName, value), parameterName);
        }

        return parsed;
    }

    private static string? Format(DateTime? value) =>
        value?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");

    private static string Format(DateTime value) =>
        value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
}
