using ArgosSharp.Desktop.Configuration;
using ArgosSharp.Desktop.Services;
using FluentAssertions;
using NUnit.Framework;

namespace ArgosSharp.Desktop.UnitTests.Localization;

[TestFixture]
public class DesktopLocalizerTests
{
    private string _dataDirectory = null!;
    private TestPaths _paths = null!;

    [SetUp]
    public void SetUp()
    {
        _dataDirectory = Path.Combine(
            Path.GetTempPath(),
            "argossharp-i18n-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dataDirectory);
        _paths = new TestPaths(_dataDirectory);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_dataDirectory))
            Directory.Delete(_dataDirectory, recursive: true);
    }

    [Test]
    public void Constructor_WhenNoPreference_UsesPortuguese()
    {
        var localizer = new DesktopLocalizer(_paths);

        localizer.CurrentLanguage.Should().Be("pt-BR");
        localizer.Get("Form.Create").Should().Be("Criar job");
    }

    [Test]
    public void Constructor_WhenPreferenceIsEnglish_UsesEnglish()
    {
        File.WriteAllText(Path.Combine(_dataDirectory, "ui-language.txt"), "en-US");

        var localizer = new DesktopLocalizer(_paths);

        localizer.CurrentLanguage.Should().Be("en-US");
        localizer.Get("Form.Create").Should().Be("Create job");
    }

    [Test]
    public void Constructor_WhenPreferenceIsInvalid_FallsBackToPortuguese()
    {
        File.WriteAllText(Path.Combine(_dataDirectory, "ui-language.txt"), "fr-FR");

        var localizer = new DesktopLocalizer(_paths);

        localizer.CurrentLanguage.Should().Be("pt-BR");
    }

    [Test]
    public void SetLanguage_WhenEnglish_PersistsAndRaisesEvent()
    {
        var localizer = new DesktopLocalizer(_paths);
        var raised = 0;
        localizer.LanguageChanged += (_, _) => raised++;

        localizer.SetLanguage("en-US");

        localizer.CurrentLanguage.Should().Be("en-US");
        localizer.Get("Executions").Should().Be("Executions");
        File.ReadAllText(Path.Combine(_dataDirectory, "ui-language.txt")).Should().Be("en-US");
        raised.Should().Be(1);
    }

    [Test]
    public void SetLanguage_WhenSameLanguage_DoesNotRaiseEvent()
    {
        var localizer = new DesktopLocalizer(_paths);
        var raised = 0;
        localizer.LanguageChanged += (_, _) => raised++;

        localizer.SetLanguage("pt-BR");

        raised.Should().Be(0);
    }

    [Test]
    public void SetLanguage_WhenUnsupported_Throws()
    {
        var localizer = new DesktopLocalizer(_paths);

        Action act = () => localizer.SetLanguage("fr-FR");

        act.Should().Throw<ArgumentException>();
    }

    [Test]
    public void Get_WithArguments_FormatsTextInCurrentLanguage()
    {
        var localizer = new DesktopLocalizer(_paths);

        localizer.Get("Message.JobCreated", 7).Should().Be("Job #7 criado.");

        localizer.SetLanguage("en-US");
        localizer.Get("Message.JobCreated", 7).Should().Be("Job #7 created.");
    }

    [Test]
    public void Get_WhenKeyMissing_ReturnsKey()
    {
        var localizer = new DesktopLocalizer(_paths);

        localizer.Get("Missing.Key").Should().Be("Missing.Key");
    }

    [Test]
    public void ResolveErrorMessage_WhenKnownInfrastructureMessage_ReturnsLocalizedText()
    {
        var localizer = new DesktopLocalizer(_paths);

        localizer.ResolveErrorMessage("Storage path is invalid.").Should().Be("Caminho de artefato inválido.");

        localizer.SetLanguage("en-US");
        localizer.ResolveErrorMessage("Storage path is invalid.").Should().Be("Artifact path is invalid.");
    }

    [Test]
    public void ResolveErrorMessage_WhenLocalAppPathsMessage_ReturnsLocalizedText()
    {
        var localizer = new DesktopLocalizer(_paths);

        localizer.ResolveErrorMessage("Artifact storage key must be relative.").Should().Be("A chave de artefato deve ser relativa.");

        localizer.SetLanguage("en-US");
        localizer.ResolveErrorMessage("Artifact path escapes the local artifacts root.").Should().Be("Artifact path escapes the local artifacts root.");
    }

    [Test]
    public void ResolveErrorMessage_WhenCsvExportMessage_ReturnsLocalizedText()
    {
        var localizer = new DesktopLocalizer(_paths);

        localizer.ResolveErrorMessage("CSV export is not supported for ArgosSharp.JobType.")
            .Should().Be("Exportação CSV não suportada para este tipo de job.");
    }

    [Test]
    public void ResolveErrorMessage_WhenUnknown_ReturnsOriginalMessage()
    {
        var localizer = new DesktopLocalizer(_paths);

        localizer.ResolveErrorMessage("some raw error").Should().Be("some raw error");
    }

    private sealed class TestPaths(string dataDirectory) : ILocalAppPaths
    {
        public string RootDirectory => Directory.GetParent(dataDirectory)?.FullName ?? dataDirectory;
        public string DataDirectory => dataDirectory;
        public string ArtifactsDirectory => Path.Combine(RootDirectory, "artifacts");
        public string LogsDirectory => Path.Combine(RootDirectory, "logs");
        public string DatabasePath => Path.Combine(dataDirectory, "argos.db");

        public void EnsureDirectories() => Directory.CreateDirectory(dataDirectory);

        public string ResolveArtifactPath(string storageKey) =>
            throw new NotSupportedException();

        public string ResolveExecutionDirectory(int jobId, int executionId, string? storageKey) =>
            throw new NotSupportedException();
    }
}
