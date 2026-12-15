using ArgosSharp.Domain.Enums;

namespace ArgosSharp.Application.Contracts.Jobs
{
    public sealed class JobRequest
    {
        public string Name { get; set; } = null!;
        public JobType JobType { get; set; }
        public JobParametersDto Parameters { get; set; } = null!;
        public JobPriority Priority { get; set; }
        public bool Enabled { get; set; } = true;
    }
}
