using ArgosSharp.Application.Contracts.Jobs;
using FluentValidation;

namespace ArgosSharp.Api.Validators
{
    internal sealed class JobParametersDtoValidator : AbstractValidator<JobParametersDto>
    {
        public JobParametersDtoValidator()
        {
            RuleFor(x => x.Query)
                .NotEmpty().WithMessage("Query Parameters are required.");

            RuleFor(x => x.Sources)
                .NotEmpty().WithMessage("Sources are required.");

            RuleForEach(x => x.Sources)
                .NotEmpty().WithMessage("Source must not be empty.");

            RuleFor(x => x.Depth)
                .GreaterThan(0).WithMessage("Depth must be greater than 0");
        }
    }
}
