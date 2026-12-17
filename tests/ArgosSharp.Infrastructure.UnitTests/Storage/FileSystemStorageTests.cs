using ArgosSharp.Infrastructure.Storage;
using FluentAssertions;
using System.Text;

namespace ArgosSharp.Infrastructure.UnitTests.Storage;

[TestFixture]
public class FileSystemStorageTests
{
    private FileSystemStorage _sut = null!;
    private string _testScope = null!;

    [SetUp]
    public void SetUp()
    {
        _sut = new FileSystemStorage();
        _testScope = $"tests/{Guid.NewGuid():N}";
    }

    [TearDown]
    public void TearDown()
    {
        var fullPath = Path.Combine(GetBasePath(), _testScope.Replace('/', Path.DirectorySeparatorChar));
        if (Directory.Exists(fullPath))
        {
            Directory.Delete(fullPath, recursive: true);
        }
    }

    [Test]
    public async Task UploadAsync_WhenValidInput_ShouldCreateFileAndReturnResult()
    {
        // Arrange
        var storageKey = $"{_testScope}/jobs/1/executions/2/result.csv";
        var bytes = Encoding.UTF8.GetBytes("hello,argos");
        await using var content = new MemoryStream(bytes);

        // Act
        var result = await _sut.UploadAsync(content, storageKey, "text/csv", CancellationToken.None);

        // Assert
        result.StorageKey.Should().Be(storageKey);
        result.ContentType.Should().Be("text/csv");
        result.Size.Should().Be(bytes.Length);

        var fullPath = Path.Combine(GetBasePath(), storageKey.Replace('/', Path.DirectorySeparatorChar));
        File.Exists(fullPath).Should().BeTrue();
        (await File.ReadAllBytesAsync(fullPath)).Should().Equal(bytes);
    }

    [Test]
    public async Task UploadAsync_WhenStoragePathIsRooted_ShouldThrow()
    {
        // Arrange
        var rootedPath = Path.Combine(Path.GetTempPath(), "argos-escape.csv");
        await using var content = new MemoryStream(Encoding.UTF8.GetBytes("x"));

        // Act
        var act = async () => await _sut.UploadAsync(content, rootedPath, "text/csv", CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task UploadAsync_WhenStoragePathEscapesRoot_ShouldThrow()
    {
        // Arrange
        var storageKey = $"{_testScope}/../escape.csv";
        await using var content = new MemoryStream(Encoding.UTF8.GetBytes("x"));

        // Act
        var act = async () => await _sut.UploadAsync(content, storageKey, "text/csv", CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task DeleteAsync_WhenFileExists_ShouldDeleteFile()
    {
        // Arrange
        var storageKey = $"{_testScope}/jobs/1/executions/2/result.csv";
        await using (var content = new MemoryStream(Encoding.UTF8.GetBytes("hello")))
        {
            await _sut.UploadAsync(content, storageKey, "text/csv", CancellationToken.None);
        }

        var fullPath = Path.Combine(GetBasePath(), storageKey.Replace('/', Path.DirectorySeparatorChar));
        File.Exists(fullPath).Should().BeTrue();

        // Act
        await _sut.DeleteAsync(storageKey, CancellationToken.None);

        // Assert
        File.Exists(fullPath).Should().BeFalse();
    }

    [Test]
    public async Task DeleteAsync_WhenFileDoesNotExist_ShouldNotThrow()
    {
        // Arrange
        var storageKey = $"{_testScope}/jobs/1/executions/99/missing.csv";

        // Act
        var act = async () => await _sut.DeleteAsync(storageKey, CancellationToken.None);

        // Assert
        await act.Should().NotThrowAsync();
    }

    private static string GetBasePath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ArgosSharp", "artifacts");
    }
}
