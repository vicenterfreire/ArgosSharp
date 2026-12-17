using ArgosSharp.Application.Contracts.Jobs;
using FluentAssertions;

namespace ArgosSharp.Application.UnitTests.Contracts
{
    [TestFixture]
    public class JobRequestTests
    {
        [Test]
        public void EnabledProperty_ShouldDefaultToTrue()
        {
            // Act
            var request = new JobRequest();

            // Assert
            request.Enabled.Should().BeTrue();
        }
    }
}

