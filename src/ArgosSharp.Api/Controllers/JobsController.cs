using Microsoft.AspNetCore.Mvc;
using FluentValidation;

using ArgosSharp.Api.Localization;
using ArgosSharp.Application.Contracts.Jobs;
using ArgosSharp.Application.UseCase.Jobs.CreateJob;
using ArgosSharp.Application.UseCase.Jobs.GetJob;
using AutoMapper;

namespace ArgosSharp.Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class JobsController(
        ICreateJobUseCase createJobUseCase,
        IGetJobUseCase getJobUseCase,
        IValidator<JobRequest> createJobValidator,
        IMapper mapper
    ) : ControllerBase
    {
        [HttpGet(Name="GetJobs")]
        [ActionName(nameof(GetJobsAsync))]
        [ProducesResponseType(typeof(IEnumerable<JobResponse>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<JobResponse>>> GetJobsAsync()
        {
            var jobs = await getJobUseCase.GetJobsAsync();
            return Ok(mapper.Map<IEnumerable<JobResponse>>(jobs));
        }

        [HttpGet("{id:int}", Name = "GetJobById")]
        [ActionName(nameof(GetJobById))]
        [ProducesResponseType(typeof(JobResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<JobResponse>> GetJobById(int id)
        {
            var language = GetLanguage();
            var job = await getJobUseCase.GetJobAsync(id);
            if (job is null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = ApiTextCatalog.Get(language, "Error.JobNotFound.Title"),
                    Detail = ApiTextCatalog.Get(language, "Error.JobNotFound.Detail", id),
                    Status = StatusCodes.Status404NotFound
                });
            }

            return Ok(mapper.Map<JobResponse>(job));
        }

        [HttpPost(Name="CreateJob")]
        [ActionName(nameof(CreateJobAsync))]
        [ProducesResponseType(typeof(JobResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<JobResponse>> CreateJobAsync([FromBody] JobRequest jobRequest)
        {
            var language = GetLanguage();
            var validationContext = new ValidationContext<JobRequest>(jobRequest);
            validationContext.RootContextData[ApiTextCatalog.LanguageContextKey] = language;

            var validationResult = await createJobValidator.ValidateAsync(validationContext);
            if (!validationResult.IsValid)
            {
                foreach (var error in validationResult.Errors)
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);

                return ValidationProblem(ModelState);
            }

            var job = await createJobUseCase.CreateJob(jobRequest);

            return CreatedAtAction(nameof(GetJobById), new { id = job.Id }, mapper.Map<JobResponse>(job));
        }

        private string GetLanguage() =>
            ApiTextCatalog.Normalize(Request.Headers.AcceptLanguage.ToString());
    }
}
