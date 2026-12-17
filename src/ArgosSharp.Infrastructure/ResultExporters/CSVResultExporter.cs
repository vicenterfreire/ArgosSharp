using ArgosSharp.Application.Interfaces.ResultExporters;
using ArgosSharp.Domain.Enums;
using ArgosSharp.Domain.ValueObjects;
using CsvHelper;
using System.Text;

namespace ArgosSharp.Infrastructure.ResultExporters
{
    internal class CSVResultExporter : IResultExporter
    {
        private const string Extension = ".csv";
        private const string ContentType = "csv";

        public bool CanHandle(ExportFormat format) => format == ExportFormat.CSV;

        public Task<ResultExport> Export(JobExecutionResult result)
        {
            // CsvHelper 34 only writes [CsvRecord] types or dynamic records.
            // Dictionaries keep the Domain free from CsvHelper attributes.
            var rows = ToRows(result);

            using var writer = new StringWriter();
            using var csv = CsvWriter.Create(writer);

            csv.WriteRecords(rows);
            csv.Flush();

            var bytes = Encoding.UTF8.GetBytes(writer.ToString());
            var stream = new MemoryStream(bytes);

            return Task.FromResult(new ResultExport(Content: stream, FileName: "export.csv", ContentType: ContentType, Extension: Extension));
        }

        private static IEnumerable<Dictionary<string, object?>> ToRows(JobExecutionResult result)
        {
            if (result.JobType == typeof(NewsArticle))
            {
                return result.Data.Cast<NewsArticle>().Select(article => new Dictionary<string, object?>
                {
                    ["Title"] = article.Title,
                    ["DateTime"] = article.DateTime,
                    ["Year"] = article.Year,
                    ["Link"] = article.Link,
                    ["Abstract"] = article.Abstract,
                    ["Source"] = article.Source
                });
            }

            if (result.JobType == typeof(JobPosting))
            {
                return result.Data.Cast<JobPosting>().Select(job => new Dictionary<string, object?>
                {
                    ["Title"] = job.Title,
                    ["Link"] = job.Link,
                    ["Description"] = job.Description,
                    ["Source"] = job.Source
                });
            }

            throw new NotSupportedException($"CSV export is not supported for {result.JobType.FullName}.");
        }
    }
}
