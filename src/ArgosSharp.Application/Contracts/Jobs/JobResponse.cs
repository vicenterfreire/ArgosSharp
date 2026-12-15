using ArgosSharp.Domain.Enums;

namespace ArgosSharp.Application.Contracts.Jobs
{
    public sealed class JobResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public JobType JobType { get; set; }
        public JobParametersDto Parameters { get; set; } = null!;
        public JobPriority Priority { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
    }
}
