using ArgosSharp.Application.Contracts.Jobs;
using ArgosSharp.Application.UseCase.Scraper;
using FluentValidation;

namespace ArgosSharp.Api.Validators
{
    internal class CreateJobValidator : AbstractValidator<JobRequest>
    {
        public CreateJobValidator(IScraperContext? scraperContext = null)
        {
            RuleFor(x => x.Name)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("Name is required")
                .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Name is required");

            RuleFor(x => x.JobType)
                .IsInEnum().WithMessage("Invalid JobType");

            RuleFor(x => x.Priority)
                .IsInEnum().WithMessage("Invalid Priority");

            RuleFor(x => x.Parameters)
                .NotNull().WithMessage("Parameters are required.")
                .SetValidator(new JobParametersDtoValidator());

            if (scraperContext is not null)
            {
                RuleForEach(x => x.Parameters!.Sources)
                    .Must((request, source) => scraperContext.IsKnowSource(source, request.JobType))
                    .When(x => x.Parameters?.Sources is not null)
                    .WithMessage("Source '{PropertyValue}' is not registered for the selected job type.");
            }
        }
    }
}
