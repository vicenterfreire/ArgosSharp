using ArgosSharp.Domain.Entity;

namespace ArgosSharp.Application.UseCase.Jobs.GetJob
{
    public interface IGetJobUseCase
    {
        /// <summary>
        /// Retrieves all jobs currently stored.
        /// </summary>
        /// <returns>A task that returns the stored jobs.</returns>
        Task<IEnumerable<Job>> GetJobsAsync();

        /// <summary>
        /// Retrieves a single job by its identifier.
        /// </summary>
        /// <param name="id">Identifier of the job to retrieve.</param>
        /// <returns>A task that returns the job if found, or null if not found.</returns>
        Task<Job?> GetJobAsync(int id);
    }
}
