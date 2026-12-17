using ArgosSharp.Desktop.Configuration;
using FluentAssertions;

namespace ArgosSharp.Desktop.UnitTests.Configuration;

[TestFixture]
public class LocalAppPathsTests
{
    private LocalAppPaths _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new LocalAppPaths();

    [Test]
    public void ResolveArtifactPath_WhenKeyIsRelative_ShouldStayInsideArtifactsRoot()
    {
        var resolved = _sut.ResolveArtifactPath("jobs/1/executions/2/result.csv");

        resolved.Should().StartWith(_sut.ArtifactsDirectory);
        Path.GetFileName(resolved).Should().Be("result.csv");
    }

    [TestCase("../escape.csv")]
    [TestCase("jobs/../../escape.csv")]
    public void ResolveArtifactPath_WhenKeyEscapesRoot_ShouldThrow(string storageKey)
    {
        var act = () => _sut.ResolveArtifactPath(storageKey);

        act.Should().Throw<ArgumentException>();
    }

    [Test]
    public void ResolveArtifactPath_WhenKeyIsRooted_ShouldThrow()
    {
        var rooted = Path.Combine(Path.GetTempPath(), "escape.csv");

        var act = () => _sut.ResolveArtifactPath(rooted);

        act.Should().Throw<ArgumentException>();
    }
}
