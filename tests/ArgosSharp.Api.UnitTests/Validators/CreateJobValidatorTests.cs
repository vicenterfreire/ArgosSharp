using ArgosSharp.Api.Validators;
using ArgosSharp.Application.Contracts.Jobs;
using ArgosSharp.Application.UseCase.Scraper;
using ArgosSharp.Domain.Enums;
using FluentAssertions;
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

        [Test]
        public void Validate_WhenParametersIsNull_ShouldHaveValidationError()
        {
            // Arrange
            var request = ValidRequest();
            request.Parameters = null!;

            // Act
            var result = _validator.Validate(request);

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().ContainSingle(error =>
                error.PropertyName == nameof(JobRequest.Parameters)
                && error.ErrorMessage == "Parameters are required.");
        }

        [Test]
        public void Validate_WhenRequestIsValid_ShouldPassValidation()
        {
            // Arrange
            var request = ValidRequest();

            // Act
            var result = _validator.Validate(request);

            // Assert
            result.IsValid.Should().BeTrue();
            result.Errors.Should().BeEmpty();
        }

        [TestCase("")]
        [TestCase("   ")]
        public void Validate_WhenNameIsEmptyOrWhitespace_ShouldHaveValidationError(string name)
        {
            // Arrange
            var request = ValidRequest();
            request.Name = name;

            // Act
            var result = _validator.Validate(request);

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == nameof(JobRequest.Name)
                && error.ErrorMessage == "Name is required");
        }

        [Test]
        public void Validate_WhenQueryIsEmpty_ShouldHaveValidationError()
        {
            // Arrange
            var request = ValidRequest();
            request.Parameters = new JobParametersDto
            {
                Query = "",
                Sources = ["https://example.com"],
                Depth = 1
            };

            // Act
            var result = _validator.Validate(request);

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == $"{nameof(JobRequest.Parameters)}.{nameof(JobParametersDto.Query)}");
        }

        [Test]
        public void Validate_WhenSourcesIsEmpty_ShouldHaveValidationError()
        {
            // Arrange
            var request = ValidRequest();
            request.Parameters = new JobParametersDto
            {
                Query = "Some Test",
                Sources = [],
                Depth = 1
            };

            // Act
            var result = _validator.Validate(request);

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == $"{nameof(JobRequest.Parameters)}.{nameof(JobParametersDto.Sources)}");
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Validate_WhenDepthIsNotPositive_ShouldHaveValidationError(int depth)
        {
            // Arrange
            var request = ValidRequest();
            request.Parameters = new JobParametersDto
            {
                Query = "Some Test",
                Sources = ["https://example.com"],
                Depth = depth
            };

            // Act
            var result = _validator.Validate(request);

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == $"{nameof(JobRequest.Parameters)}.{nameof(JobParametersDto.Depth)}"
                && error.ErrorMessage == "Depth must be greater than 0");
        }

        [Test]
        public void Validate_WhenDepthIsPositive_ShouldPassValidation()
        {
            // Arrange
            var request = ValidRequest();
            request.Parameters = new JobParametersDto
            {
                Query = "Some Test",
                Sources = ["https://example.com"],
                Depth = 1
            };

            // Act
            var result = _validator.Validate(request);

            // Assert
            result.IsValid.Should().BeTrue();
            result.Errors.Should().BeEmpty();
        }

        [TestCase(JobType.NewsArticles)]
        public void Validate_WhenJobTypeIsNewsArticles_ShouldPassValidation(JobType jobType)
        {
            // Arrange
            var request = ValidRequest();
            request.JobType = jobType;

            // Act
            var result = _validator.Validate(request);

            // Assert
            result.IsValid.Should().BeTrue();
            result.Errors.Should().BeEmpty();
        }

        [Test]
        public void Validate_WhenJobTypeIsInvalid_ShouldHaveValidationError()
        {
            // Arrange
            var request = ValidRequest();
            request.JobType = (JobType)999;

            // Act
            var result = _validator.Validate(request);

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == nameof(JobRequest.JobType)
                && error.ErrorMessage == "Invalid JobType");
        }

        [Test]
        public void Validate_WhenPriorityIsInvalid_ShouldHaveValidationError()
        {
            // Arrange
            var request = ValidRequest();
            request.Priority = (JobPriority)999;

            // Act
            var result = _validator.Validate(request);

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == nameof(JobRequest.Priority)
                && error.ErrorMessage == "Invalid Priority");
        }

        [Test]
        public void Validate_WhenSourceItemIsEmpty_ShouldHaveValidationError()
        {
            // Arrange
            var request = ValidRequest();
            request.Parameters = new JobParametersDto
            {
                Query = "Some Test",
                Sources = [""],
                Depth = 1
            };

            // Act
            var result = _validator.Validate(request);

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == "Parameters.Sources[0]"
                && error.ErrorMessage == "Source must not be empty.");
        }

        [Test]
        public void Validate_WhenSourceIsNotRegisteredForJobType_ShouldHaveValidationError()
        {
            // Arrange
            var scraperContext = new Mock<IScraperContext>();
            scraperContext.Setup(x => x.IsKnowSource("unknown-source", JobType.NewsArticles)).Returns(false);
            var validator = new CreateJobValidator(scraperContext.Object);

            var request = ValidRequest();
            request.Parameters = new JobParametersDto
            {
                Query = "Some Test",
                Sources = ["unknown-source"],
                Depth = 1
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(error =>
                error.PropertyName == "Parameters.Sources[0]"
                && error.ErrorMessage == "Source 'unknown-source' is not registered for the selected job type.");
            scraperContext.Verify(x => x.IsKnowSource("unknown-source", JobType.NewsArticles), Times.Once);
        }

        [Test]
        public void Validate_WhenSourceIsRegisteredForJobType_ShouldPassValidation()
        {
            // Arrange
            var scraperContext = new Mock<IScraperContext>();
            scraperContext.Setup(x => x.IsKnowSource("caraguatatuba", JobType.NewsArticles)).Returns(true);
            var validator = new CreateJobValidator(scraperContext.Object);

            var request = ValidRequest();
            request.Parameters = new JobParametersDto
            {
                Query = "Some Test",
                Sources = ["caraguatatuba"],
                Depth = 1
            };

            // Act
            var result = validator.Validate(request);

            // Assert
            result.IsValid.Should().BeTrue();
            result.Errors.Should().BeEmpty();
            scraperContext.Verify(x => x.IsKnowSource("caraguatatuba", JobType.NewsArticles), Times.Once);
        }
    }
}
