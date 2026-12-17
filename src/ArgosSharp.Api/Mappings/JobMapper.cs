using ArgosSharp.Application.Contracts.Jobs;
using ArgosSharp.Domain.Entity;
using ArgosSharp.Domain.ValueObjects;
using AutoMapper;

namespace ArgosSharp.Api.Mappings;

public class JobMapper : Profile
{
    public JobMapper()
    {
        CreateMap<Job, JobResponse>();
        CreateMap<JobParameters, JobParametersDto>();
    }
}