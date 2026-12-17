using ArgosSharp.Api.Mappings;
using ArgosSharp.Application.Contracts.Jobs;
using ArgosSharp.Domain.Entity;
using ArgosSharp.Domain.Enums;
using ArgosSharp.Domain.ValueObjects;
using AutoMapper;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace ArgosSharp.Api.UnitTests.Mappings
{
    [TestFixture]
    public class JobMapperTests
    {
        private ServiceProvider _provider;
        private IMapper _mapper;

        [SetUp]
        public void Setup()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddAutoMapper(cfg => cfg.AddProfile<JobMapper>());

            _provider = services.BuildServiceProvider();
            _mapper = _provider.GetRequiredService<IMapper>();
        }

        [TearDown]
        public void TearDown() => _provider.Dispose();

        [Test]
        public void Configuration_ShouldBeValid()
        {
            var configuration = _provider.GetRequiredService<IConfigurationProvider>();

            configuration.AssertConfigurationIsValid();
        }

        [Test]
        public void Map_FromJob_ShouldProduceJobResponse()
        {
            // Arrange
            var job = new Job(
                " News ",
                JobType.NewsArticles,
                new JobParameters("python", ["caraguatatuba"], 2),
                JobPriority.High,
                true);

            // Act
            var response = _mapper.Map<JobResponse>(job);

            // Assert
            response.Should().NotBeNull();
            response.Name.Should().Be(job.Name);
            response.JobType.Should().Be(job.JobType);
            response.Priority.Should().Be(job.Priority);
            response.Parameters.Should().NotBeNull();
            response.Parameters.Query.Should().Be(job.Parameters.Query);
            response.Parameters.Depth.Should().Be(job.Parameters.Depth);
            response.Parameters.Sources.Should().BeEquivalentTo(job.Parameters.Sources);
            response.CreatedAtUtc.Should().Be(job.CreatedAtUtc);
            response.UpdatedAtUtc.Should().BeNull();
        }
    }
}
