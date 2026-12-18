using ArgosSharp.Api.Controllers;
using ArgosSharp.Api.Localization;
using ArgosSharp.Application.Contracts.Jobs;
using ArgosSharp.Application.UseCase.Jobs.CreateJob;
using ArgosSharp.Application.UseCase.Jobs.GetJob;
using ArgosSharp.Domain.Entity;
using ArgosSharp.Domain.Enums;
using ArgosSharp.Domain.ValueObjects;
using AutoMapper;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace ArgosSharp.Api.UnitTests.Controllers
{
    [TestFixture]
    public class JobsControllerTests
    {
        private Mock<ICreateJobUseCase> _createJobUseCaseMock;
        private Mock<IGetJobUseCase> _getJobUseCaseMock;
        private Mock<IValidator<JobRequest>> _validatorMock;
        private Mock<IMapper> _mapperMock;
        private JobsController _jobsController;

        [SetUp]
        public void Setup()
        {
            _createJobUseCaseMock = new Mock<ICreateJobUseCase>();
            _getJobUseCaseMock = new Mock<IGetJobUseCase>();
            _validatorMock = new Mock<IValidator<JobRequest>>();
            _mapperMock = new Mock<IMapper>();

            var services = new ServiceCollection();
            services.AddControllers();
            var requestServices = services.BuildServiceProvider();

            _jobsController = new JobsController(
                _createJobUseCaseMock.Object,
                _getJobUseCaseMock.Object,
                _validatorMock.Object,
                _mapperMock.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext { RequestServices = requestServices }
                }
            };
        }

        private void SetAcceptLanguage(string value) =>
            _jobsController.ControllerContext.HttpContext.Request.Headers.AcceptLanguage = value;

        [Test]
        public async Task GetJobsAsync_WhenJobsExist_ShouldReturnListOfJobResponses()
        {
            var jobs = new List<Job>
            {
                new("Job 1", JobType.NewsArticles, new JobParameters("python", ["https://example.com"], 1), JobPriority.High, true),
                new("Job 2", JobType.JobPosting, new JobParameters("c#", ["https://example.org"], 2), JobPriority.Normal, true)
            };
            var responses = new List<JobResponse> { new() { Id = 1, Name = "Job 1" }, new() { Id = 2, Name = "Job 2" } };
            _getJobUseCaseMock.Setup(x => x.GetJobsAsync()).ReturnsAsync(jobs);
            _mapperMock.Setup(x => x.Map<IEnumerable<JobResponse>>(jobs)).Returns(responses);

            var result = await _jobsController.GetJobsAsync();

            var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().BeEquivalentTo(responses);
            _getJobUseCaseMock.Verify(x => x.GetJobsAsync(), Times.Once);
        }

        [Test]
        public async Task GetJobsAsync_WhenNoJobsExist_ShouldReturnEmptyList()
        {
            var jobs = new List<Job>();
            var responses = new List<JobResponse>();
            _getJobUseCaseMock.Setup(x => x.GetJobsAsync()).ReturnsAsync(jobs);
            _mapperMock.Setup(x => x.Map<IEnumerable<JobResponse>>(jobs)).Returns(responses);

            var result = await _jobsController.GetJobsAsync();

            var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().BeAssignableTo<IEnumerable<JobResponse>>().Which.Should().BeEmpty();
        }

        [Test]
        public async Task GetJobById_WhenJobDoesNotExist_ShouldReturnNotFoundProblemDetails()
        {
            _getJobUseCaseMock.Setup(x => x.GetJobAsync(99)).ReturnsAsync((Job?)null);

            var result = await _jobsController.GetJobById(99);

            var notFoundResult = result.Result.Should().BeOfType<NotFoundObjectResult>().Subject;
            notFoundResult.StatusCode.Should().Be(StatusCodes.Status404NotFound);
            var problem = notFoundResult.Value.Should().BeOfType<ProblemDetails>().Subject;
            problem.Status.Should().Be(StatusCodes.Status404NotFound);
            problem.Title.Should().Be("Job não encontrado");
            problem.Detail.Should().Be("Nenhum job com id 99 foi encontrado.");
            _mapperMock.Verify(x => x.Map<JobResponse>(It.IsAny<Job>()), Times.Never);
        }

        [Test]
        public async Task GetJobById_WhenJobDoesNotExist_AndAcceptLanguageIsEnglish_ShouldReturnEnglishProblemDetails()
        {
            _getJobUseCaseMock.Setup(x => x.GetJobAsync(99)).ReturnsAsync((Job?)null);
            SetAcceptLanguage("en-US,en;q=0.9");

            var result = await _jobsController.GetJobById(99);

            var problem = ((NotFoundObjectResult)result.Result!).Value.Should().BeOfType<ProblemDetails>().Subject;
            problem.Title.Should().Be("Job not found");
            problem.Detail.Should().Be("No job with id 99 was found.");
        }

        [Test]
        public async Task GetJobById_WhenJobExists_ShouldReturnJobResponse()
        {
            var job = new Job("Job 1", JobType.NewsArticles, new JobParameters("python", ["https://example.com"], 1), JobPriority.High, true);
            var response = new JobResponse { Id = 1, Name = job.Name };
            _getJobUseCaseMock.Setup(x => x.GetJobAsync(1)).ReturnsAsync(job);
            _mapperMock.Setup(x => x.Map<JobResponse>(job)).Returns(response);

            var result = await _jobsController.GetJobById(1);

            var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
            okResult.Value.Should().BeEquivalentTo(response);
        }

        [Test]
        public async Task CreateJobAsync_WhenRequestIsValid_ShouldReturnCreatedWithJobResponse()
        {
            var request = new JobRequest
            {
                Name = "Test Job",
                JobType = JobType.NewsArticles,
                Parameters = new JobParametersDto { Query = "python", Sources = ["https://example.com"], Depth = 1 },
                Priority = JobPriority.High,
                Enabled = true
            };
            var job = new Job(request.Name, request.JobType, new JobParameters(request.Parameters.Query, request.Parameters.Sources, request.Parameters.Depth), request.Priority, request.Enabled);
            var response = new JobResponse { Id = 1, Name = job.Name };

            _validatorMock.Setup(x => x.ValidateAsync(It.IsAny<IValidationContext>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ValidationResult());
            _createJobUseCaseMock.Setup(x => x.CreateJob(request)).ReturnsAsync(job);
            _mapperMock.Setup(x => x.Map<JobResponse>(job)).Returns(response);

            var result = await _jobsController.CreateJobAsync(request);

            var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
            createdResult.StatusCode.Should().Be(StatusCodes.Status201Created);
            createdResult.Value.Should().BeEquivalentTo(response);
            createdResult.ActionName.Should().Be(nameof(JobsController.GetJobById));
            _createJobUseCaseMock.Verify(x => x.CreateJob(request), Times.Once);
        }

        [Test]
        public async Task CreateJobAsync_WhenRequestIsInvalid_ShouldReturnValidationProblemDetails()
        {
            var request = new JobRequest();
            var validationResult = new ValidationResult(new[] { new ValidationFailure(nameof(JobRequest.Name), "Nome é obrigatório.") });
            _validatorMock.Setup(x => x.ValidateAsync(It.IsAny<IValidationContext>(), It.IsAny<CancellationToken>())).ReturnsAsync(validationResult);

            var result = await _jobsController.CreateJobAsync(request);

            var objectResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
            objectResult.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
            var problem = objectResult.Value.Should().BeOfType<ValidationProblemDetails>().Subject;
            problem.Errors.Should().ContainKey(nameof(JobRequest.Name));
            problem.Errors[nameof(JobRequest.Name)].Should().Contain("Nome é obrigatório.");
            _createJobUseCaseMock.Verify(x => x.CreateJob(It.IsAny<JobRequest>()), Times.Never);
        }

        [Test]
        public async Task CreateJobAsync_WhenRequestIsInvalid_ShouldPassAcceptLanguageToValidator()
        {
            var request = new JobRequest();
            IValidationContext? captured = null;
            _validatorMock
                .Setup(x => x.ValidateAsync(It.IsAny<IValidationContext>(), It.IsAny<CancellationToken>()))
                .Callback<IValidationContext, CancellationToken>((ctx, _) => captured = ctx)
                .ReturnsAsync(new ValidationResult(new[] { new ValidationFailure(nameof(JobRequest.Name), "Name is required.") }));
            SetAcceptLanguage("en-US");

            await _jobsController.CreateJobAsync(request);

            captured.Should().NotBeNull();
            captured!.RootContextData.Should().ContainKey(ApiTextCatalog.LanguageContextKey);
            captured.RootContextData[ApiTextCatalog.LanguageContextKey].Should().Be(ApiTextCatalog.English);
        }
    }
}
