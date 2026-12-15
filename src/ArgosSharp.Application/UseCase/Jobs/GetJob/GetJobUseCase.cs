using ArgosSharp.Application.Interfaces.Repositories;
using ArgosSharp.Domain.Entity;

namespace ArgosSharp.Application.UseCase.Jobs.GetJob
{
    public class GetJobUseCase(IJobRepository jobRepository) : IGetJobUseCase
    {
        public async Task<IEnumerable<Job>> GetJobsAsync()
            => await jobRepository.GetAllAsync();
        
        public async Task<Job?> GetJobAsync(int id)
            => await jobRepository.GetAsync(id);
    }
}
