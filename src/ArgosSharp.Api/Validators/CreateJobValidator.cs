using ArgosSharp.Application.Contracts.Jobs;
using ArgosSharp.Application.UseCase.Scraper;
using ArgosSharp.Api.Localization;
using FluentValidation;

namespace ArgosSharp.Api.Validators
{
    internal class CreateJobValidator : AbstractValidator<JobRequest>
    {
        public CreateJobValidator(IScraperContext? scraperContext = null)
        {
            RuleFor(x => x.Name)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithApiMessage("Validation.NameRequired")
                .Must(name => !string.IsNullOrWhiteSpace(name)).WithApiMessage("Validation.NameRequired");

            RuleFor(x => x.JobType)
                .IsInEnum().WithApiMessage("Validation.InvalidJobType");

            RuleFor(x => x.Priority)
                .IsInEnum().WithApiMessage("Validation.InvalidPriority");

            RuleFor(x => x.Parameters)
                .NotNull().WithApiMessage("Validation.ParametersRequired")
                .SetValidator(new JobParametersDtoValidator());

            if (scraperContext is not null)
            {
                RuleForEach(x => x.Parameters!.Sources)
                    .Must((request, source) => scraperContext.IsKnowSource(source, request.JobType))
                    .When(x => x.Parameters?.Sources is not null)
                    .WithApiMessage("Validation.SourceNotRegistered", (_, source) => source);
            }
        }
    }
}
