using ArgosSharp.Application.Services.ArtifactsService;
using ArgosSharp.Application.Services.ExporterService;
using ArgosSharp.Application.Services.JobExecutionQueue;
using ArgosSharp.Application.Services.JobProcessor;
using ArgosSharp.Application.Services.JobWorker;
using ArgosSharp.Application.UseCase.Jobs.CreateJob;
using ArgosSharp.Application.UseCase.Jobs.GetJob;
using ArgosSharp.Application.UseCase.JobsExecution.CreateJobExecution;
using ArgosSharp.Application.UseCase.Scraper;
using Microsoft.Extensions.DependencyInjection;

namespace ArgosSharp.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection service)
        {
            service.AddApplicationCore();
            service.AddHostedService<JobWorker>();

            return service;
        }

        /// <summary>
        /// Registers Application services without the in-memory worker.
        /// Hosts that need a different queue/worker (for example the desktop
        /// durable queue) can compose their own hosted services on top of this.
        /// </summary>
        public static IServiceCollection AddApplicationCore(this IServiceCollection service)
        {
            service.AddSingleton<IJobExecutionQueue, JobExecutionQueue>();

            service.AddScoped<IScraperContext, ScraperContext>();
            service.AddScoped<IJobProcessorService, JobProcessorService>();
            service.AddScoped<IArtifactsService, ArtifactsService>();
            service.AddScoped<IExportService, ExportService>();

            service.AddScoped<ICreateJobUseCase, CreateJobUseCase>();
            service.AddScoped<IGetJobUseCase, GetJobUseCase>();

            service.AddScoped<ICreateJobExecutionUseCase, CreateJobExecutionUseCase>();

            return service;
        }
    }
}

