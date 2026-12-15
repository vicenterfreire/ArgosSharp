using ArgosSharp.Domain.Entity;
using ArgosSharp.Application.Contracts.Jobs;

namespace ArgosSharp.Application.UseCase.Jobs.CreateJob
{
    public interface ICreateJobUseCase
    {
        /// <summary>
        /// Creates and persists a new <see cref="Job"/> from the supplied request.
        /// Domain invariants are enforced while the job is created; the use case does
        /// not enqueue or process the job.
        /// </summary>
        /// <param name="jobRequest">The job definition to create.</param>
        /// <returns>The created and persisted <see cref="Job"/> instance.</returns>
        Task<Job> CreateJob(JobRequest jobRequest);
    }
}
