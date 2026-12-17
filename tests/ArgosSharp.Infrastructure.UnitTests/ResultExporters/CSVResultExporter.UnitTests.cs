using ArgosSharp.Domain.ValueObjects;
using ArgosSharp.Infrastructure.ResultExporters;
using FluentAssertions;

namespace ArgosSharp.Infrastructure.UnitTests.ResultExporters
{
    public class CSVResultExporterTests
    {
        private readonly CSVResultExporter _exporter = new();

        [Test]
        public async Task Export_WhenNewsArticles_WritesCsvWithHeadersAndValues()
        {
            var article = new NewsArticle(
                "Titulo, com virgula",
                new DateTime(2026, 12, 25),
                2026,
                "https://example.com/noticia",
                "Resumo",
                "caraguatatuba");
            var result = new JobExecutionResult(typeof(NewsArticle), [article]);

            var export = await _exporter.Export(result);
            var csv = await ReadAsync(export);

            csv.Should().Contain("Title,DateTime,Year,Link,Abstract,Source");
            csv.Should().Contain("\"Titulo, com virgula\"");
            csv.Should().Contain("https://example.com/noticia");
            csv.Should().Contain("caraguatatuba");
            export.FileName.Should().Be("export.csv");
            export.Extension.Should().Be(".csv");
            export.ContentType.Should().Be("csv");
        }

        [Test]
        public async Task Export_WhenJobPostings_WritesCsvWithHeadersAndValues()
        {
            var job = new JobPosting("Vaga", "https://example.com/vaga", "Descricao", "indeed");
            var result = new JobExecutionResult(typeof(JobPosting), [job]);

            var export = await _exporter.Export(result);
            var csv = await ReadAsync(export);

            csv.Should().Contain("Title,Link,Description,Source");
            csv.Should().Contain("https://example.com/vaga");
        }

        [Test]
        public void Export_WhenJobTypeIsUnsupported_ThrowsNotSupportedException()
        {
            var result = new JobExecutionResult(typeof(object), []);

            Action act = () => _exporter.Export(result);

            act.Should().Throw<NotSupportedException>();
        }

        private static async Task<string> ReadAsync(ResultExport export)
        {
            using var reader = new StreamReader(export.Content, leaveOpen: true);
            return await reader.ReadToEndAsync();
        }
    }
}
