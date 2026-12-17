using ArgosSharp.Api.Mappings;
using AutoMapper;

namespace ArgosSharp.Api.DependencyInjection;

internal static class MappingsDependencies
{
    internal static IServiceCollection AddMappingsDependencies(this IServiceCollection services)
    {
        services.AddAutoMapper(cfg => cfg.AddProfile<JobMapper>());
        return services;
    }
}