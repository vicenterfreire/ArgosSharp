using ArgosSharp.Api.Localization;
using ArgosSharp.Application.Contracts.Jobs;
using FluentValidation;

namespace ArgosSharp.Api.Validators
{
    internal sealed class JobParametersDtoValidator : AbstractValidator<JobParametersDto>
    {
        public JobParametersDtoValidator()
        {
            RuleFor(x => x.Query)
                .NotEmpty().WithApiMessage("Validation.QueryRequired");

            RuleFor(x => x.Sources)
                .NotEmpty().WithApiMessage("Validation.SourcesRequired");

            RuleForEach(x => x.Sources)
                .NotEmpty().WithApiMessage("Validation.SourceEmpty");

            RuleFor(x => x.Depth)
                .GreaterThan(0).WithApiMessage("Validation.DepthGreaterThanZero");
        }
    }
}
