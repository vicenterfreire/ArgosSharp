using FluentValidation;

using ArgosSharp.Api.Validators;

namespace ArgosSharp.Api.DependencyInjection
{
    internal static class ValidatorsDependencies
    {
        internal static IServiceCollection AddValidators(this IServiceCollection services)
        {
            services.AddValidatorsFromAssemblyContaining<CreateJobValidator>(includeInternalTypes: true);

            return services;
        }
    }
}
