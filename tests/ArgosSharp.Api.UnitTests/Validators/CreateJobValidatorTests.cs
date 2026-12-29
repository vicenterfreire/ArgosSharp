using ArgosSharp.Api.Localization;
using ArgosSharp.Api.Validators;
using ArgosSharp.Application.Contracts.Jobs;
using ArgosSharp.Application.UseCase.Scraper;
using ArgosSharp.Domain.Enums;
using FluentAssertions;
using FluentValidation;
using Moq;

namespace ArgosSharp.Api.UnitTests.Validators
{
    [TestFixture]
    public class CreateJobValidatorTests
    {
        private CreateJobValidator _validator;

        [SetUp]
        public void Setup()
        {
            _validator = new CreateJobValidator();
        }

        private static JobRequest ValidRequest() => new()
        {
            Name = "Test Job",
            JobType = JobType.NewsArticles,
            Parameters = new JobParametersDto
            {
                Query = "Some Test",
                Sources = ["https://example.com"],
                Depth = 1
            },
            Priority = JobPriority.Normal
        };

        private static ValidationContext<JobRequest> Context(JobRequest request, string language)
        {
            var context = new ValidationContext<JobRequest>(request);
            context.RootContextData[ApiTextCatalog.LanguageContextKey] = language;
            return context;
        }

        [Test]
        public void Validate_WhenParametersIsNull_ShouldHaveValidationError()
        {
            var request = ValidRequest();
            request.Parameters = null!;

            var result = _validator.Validate(request);

            result.IsValid.Should().BeFalse();
            result.Errors.Should().ContainSingle(error =>
                error.PropertyName == nameof(JobRequest.Parameters)
                && error.ErrorMessage == "Parâmetros são obrigatórios.");
        }

        [Test]
        public void Validate_WhenRequestIsValid_ShouldPassValidation()
        {
            var result = _validator.Validate(ValidRequest());
            result.IsValid.Should().BeTrue();
            result.Errors.Should().BeEmpty();
        }

        [TestCase("")]
        [TestCase("   ")]
        public void Validate_WhenNameIsEmptyOrWhitespace_ShouldHaveValidationError(string name)
        {
            var request = ValidRequest();
            request.Name = name;

            var result = _validator.Validate(request);

            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == nameof(JobRequest.Name)
                && error.ErrorMessage == "Nome é obrigatório.");
        }

        [Test]
        public void Validate_WhenQueryIsEmpty_ShouldHaveValidationError()
        {
            var request = ValidRequest();
            request.Parameters = new JobParametersDto { Query = "", Sources = ["https://example.com"], Depth = 1 };

            var result = _validator.Validate(request);

            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == $"{nameof(JobRequest.Parameters)}.{nameof(JobParametersDto.Query)}"
                && error.ErrorMessage == "O termo de busca é obrigatório.");
        }

        [Test]
        public void Validate_WhenSourcesIsEmpty_ShouldHaveValidationError()
        {
            var request = ValidRequest();
            request.Parameters = new JobParametersDto { Query = "Some Test", Sources = [], Depth = 1 };

            var result = _validator.Validate(request);

            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == $"{nameof(JobRequest.Parameters)}.{nameof(JobParametersDto.Sources)}"
                && error.ErrorMessage == "Informe ao menos uma fonte.");
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Validate_WhenDepthIsNotPositive_ShouldHaveValidationError(int depth)
        {
            var request = ValidRequest();
            request.Parameters = new JobParametersDto { Query = "Some Test", Sources = ["https://example.com"], Depth = depth };

            var result = _validator.Validate(request);

            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == $"{nameof(JobRequest.Parameters)}.{nameof(JobParametersDto.Depth)}"
                && error.ErrorMessage == "A profundidade deve ser maior que 0.");
        }

        [Test]
        public void Validate_WhenDepthIsPositive_ShouldPassValidation()
        {
            var request = ValidRequest();
            request.Parameters = new JobParametersDto { Query = "Some Test", Sources = ["https://example.com"], Depth = 1 };
            _validator.Validate(request).IsValid.Should().BeTrue();
        }

        [TestCase(JobType.NewsArticles)]
        public void Validate_WhenJobTypeIsNewsArticles_ShouldPassValidation(JobType jobType)
        {
            var request = ValidRequest();
            request.JobType = jobType;
            _validator.Validate(request).IsValid.Should().BeTrue();
        }

        [Test]
        public void Validate_WhenJobTypeIsInvalid_ShouldHaveValidationError()
        {
            var request = ValidRequest();
            request.JobType = (JobType)999;

            var result = _validator.Validate(request);

            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == nameof(JobRequest.JobType)
                && error.ErrorMessage == "Tipo de job inválido.");
        }

        [Test]
        public void Validate_WhenPriorityIsInvalid_ShouldHaveValidationError()
        {
            var request = ValidRequest();
            request.Priority = (JobPriority)999;

            var result = _validator.Validate(request);

            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == nameof(JobRequest.Priority)
                && error.ErrorMessage == "Prioridade inválida.");
        }

        [Test]
        public void Validate_WhenSourceItemIsEmpty_ShouldHaveValidationError()
        {
            var request = ValidRequest();
            request.Parameters = new JobParametersDto { Query = "Some Test", Sources = [""], Depth = 1 };

            var result = _validator.Validate(request);

            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == "Parameters.Sources[0]"
                && error.ErrorMessage == "A fonte não pode ser vazia.");
        }

        [Test]
        public void Validate_WhenSourceIsNotRegisteredForJobType_ShouldHaveValidationError()
        {
            var scraperContext = new Mock<IScraperContext>();
            scraperContext.Setup(x => x.IsKnowSource("unknown-source", JobType.NewsArticles)).Returns(false);
            var validator = new CreateJobValidator(scraperContext.Object);

            var request = ValidRequest();
            request.Parameters = new JobParametersDto { Query = "Some Test", Sources = ["unknown-source"], Depth = 1 };

            var result = validator.Validate(request);

            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == "Parameters.Sources[0]"
                && error.ErrorMessage == "A fonte 'unknown-source' não está registrada para o tipo de job selecionado.");
            scraperContext.Verify(x => x.IsKnowSource("unknown-source", JobType.NewsArticles), Times.Once);
        }

        [Test]
        public void Validate_WhenSourceIsNotRegisteredForJobType_AndLanguageIsEnglish_ShouldHaveEnglishMessage()
        {
            var scraperContext = new Mock<IScraperContext>();
            scraperContext.Setup(x => x.IsKnowSource("unknown-source", JobType.NewsArticles)).Returns(false);
            var validator = new CreateJobValidator(scraperContext.Object);

            var request = ValidRequest();
            request.Parameters = new JobParametersDto { Query = "Some Test", Sources = ["unknown-source"], Depth = 1 };

            var result = validator.Validate(Context(request, ApiTextCatalog.English));

            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == "Parameters.Sources[0]"
                && error.ErrorMessage == "Source 'unknown-source' is not registered for the selected job type.");
        }

        [Test]
        public void Validate_WhenLanguageIsEnglish_ShouldUseEnglishMessages()
        {
            var request = ValidRequest();
            request.Name = "";
            request.Parameters = null!;

            var result = _validator.Validate(Context(request, ApiTextCatalog.English));

            result.Errors.Should().Contain(error => error.ErrorMessage == "Name is required.");
            result.Errors.Should().Contain(error => error.ErrorMessage == "Parameters are required.");
        }
    }
}
