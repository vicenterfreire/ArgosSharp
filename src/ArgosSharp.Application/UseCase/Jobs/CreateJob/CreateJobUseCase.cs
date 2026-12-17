using ArgosSharp.Application.Contracts.Jobs;
using ArgosSharp.Application.Interfaces.Repositories;
using ArgosSharp.Domain.Entity;
using ArgosSharp.Domain.Factories.JobFactory;
using ArgosSharp.Domain.ValueObjects;

namespace ArgosSharp.Application.UseCase.Jobs.CreateJob
{
    public class CreateJobUseCase(
        IJobFactory jobFactory,
        IJobRepository jobRepository
    ) : ICreateJobUseCase
    {
        /// <inheritdoc cref="ICreateJobUseCase"/>
        public async Task<Job> CreateJob(JobRequest jobRequest)
        {
            // Criar Job
            var job = jobFactory.Create(
                jobRequest.Name,
                jobRequest.JobType,
                new JobParameters(jobRequest.Parameters.Query, jobRequest.Parameters.Sources, jobRequest.Parameters.Depth),
                jobRequest.Priority,
                jobRequest.Enabled
            );
            // Persistir Job
            await jobRepository.AddAsync(job);
            // Retornar resposta
            return job;
        }
    }
}
