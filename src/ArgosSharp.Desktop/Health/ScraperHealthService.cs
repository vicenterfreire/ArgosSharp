using System.IO;
using System.Text.Json;
using ArgosSharp.Application.Interfaces.Fetcher;
using ArgosSharp.Application.Interfaces.Parser;
using ArgosSharp.Application.Interfaces.Scrapers;
using ArgosSharp.Desktop.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ArgosSharp.Desktop.Health;

public interface IScraperHealthService
{
    Task<ScraperHealthDashboard> RunAsync(CancellationToken cancellationToken = default);
    Task<ScraperHealthDashboard> GetLatestAsync(CancellationToken cancellationToken = default);
}

public sealed class ScraperHealthService(
    IServiceScopeFactory scopeFactory,
    ILocalAppPaths paths,
    ILogger<ScraperHealthService> logger,
    ILoggerFactory loggerFactory) : IScraperHealthService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private const string DefaultSearchTerm = "prefeitura";

    private string HealthDirectory => Path.Combine(paths.RootDirectory, "health");
    private string LatestReportPath => Path.Combine(HealthDirectory, "latest.json");
    private string HistoryDirectory => Path.Combine(HealthDirectory, "history");

    public async Task<ScraperHealthDashboard> RunAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(HealthDirectory);
        Directory.CreateDirectory(HistoryDirectory);

        var previous = await ReadLatestAsync(cancellationToken);
        var previousBySource = (previous?.Sources ?? [])
            .ToDictionary(x => x.Source, StringComparer.OrdinalIgnoreCase);

        using var scope = scopeFactory.CreateScope();
        var scrapers = scope.ServiceProvider.GetServices<INewsArticlesScrapers>()
            .Where(x => !string.IsNullOrWhiteSpace(x.Name))
            .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var fetcher = scope.ServiceProvider.GetRequiredService<IHttpFetcher>();
        var parser = scope.ServiceProvider.GetRequiredService<IHtmlParser>();

        var reports = new List<ScraperHealthReport>();
        foreach (var scraper in scrapers)
        {
            cancellationToken.ThrowIfCancellationRequested();
            previousBySource.TryGetValue(scraper.Name, out var old);
            reports.Add(await CheckOneAsync(scraper, fetcher, parser, old, cancellationToken));
        }

        var dashboard = new ScraperHealthDashboard(
            GeneratedAtUtc: DateTimeOffset.UtcNow,
            LastRunAtUtc: DateTimeOffset.UtcNow,
            Sources: reports);

        await SaveAsync(dashboard, cancellationToken);
        return dashboard;
    }

    public async Task<ScraperHealthDashboard> GetLatestAsync(CancellationToken cancellationToken = default)
    {
        var latest = await ReadLatestAsync(cancellationToken);
        return latest ?? new ScraperHealthDashboard(DateTimeOffset.UtcNow, null, []);
    }

    private async Task<ScraperHealthReport> CheckOneAsync(
        INewsArticlesScrapers scraper,
        IHttpFetcher fetcher,
        IHtmlParser parser,
        ScraperHealthReport? previous,
        CancellationToken cancellationToken)
    {
        var source = scraper.Name.Trim();
        var checkedAt = DateTimeOffset.UtcNow;
        var probe = ScraperHealthProbeFactory.TryCreate(scraper, fetcher, parser, loggerFactory);
        if (probe is null)
        {
            return new ScraperHealthReport(source, nameof(ScraperHealthStatus.Atencao), "Atenção", checkedAt,
                null, previous?.LastOkItemCount, "Sem probe de saúde configurado para esta source.", null, null);
        }

        HealthProbeResult structure;
        try
        {
            structure = await probe.CheckStructureAsync(1, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Health structure check failed for {Source}", source);
            structure = new HealthProbeResult(false, null, false, 0, 0, ex.Message);
        }

        // Search check is informational: "sem notícias" for a term is NOT an error.
        HealthProbeResult search;
        try
        {
            search = await probe.CheckSearchAsync(DefaultSearchTerm, 1, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Health search check failed for {Source}", source);
            search = new HealthProbeResult(false, null, false, 0, 0, ex.Message);
        }

        var (status, reason) = ScraperHealthRule.Classify(structure, search, previous);
        var lastOkCount = status == ScraperHealthStatus.Ok ? structure.ArticlesMapped : previous?.LastOkItemCount;

        return new ScraperHealthReport(
            Source: source,
            Status: status.ToString(),
            StatusLabel: StatusLabel(status),
            CheckedAtUtc: checkedAt,
            ItemCount: structure.ArticlesMapped > 0 ? structure.ArticlesMapped : structure.ItemsFound,
            LastOkItemCount: lastOkCount,
            Reason: reason,
            StructureCheck: ToDetail("structure", structure),
            SearchCheck: ToDetail("search", search));
    }

    private static string StatusLabel(ScraperHealthStatus status) => status switch
    {
        ScraperHealthStatus.Ok => "OK",
        ScraperHealthStatus.SemNoticias => "Sem notícias",
        ScraperHealthStatus.Atencao => "Atenção",
        ScraperHealthStatus.Quebrado => "Quebrado",
        _ => "Desconhecido"
    };

    private static ScraperHealthCheckDetail ToDetail(string kind, HealthProbeResult result)
        => new(kind, result.Success, result.HttpStatusCode, result.SelectorPresent, result.ItemsFound, result.ArticlesMapped, result.Message);

    private async Task SaveAsync(ScraperHealthDashboard dashboard, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(dashboard, JsonOptions);
        await File.WriteAllTextAsync(LatestReportPath, json, cancellationToken);

        var historyName = $"health-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.json";
        await File.WriteAllTextAsync(Path.Combine(HistoryDirectory, historyName), json, cancellationToken);
    }

    private async Task<ScraperHealthDashboard?> ReadLatestAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(LatestReportPath))
            return null;

        try
        {
            var json = await File.ReadAllTextAsync(LatestReportPath, cancellationToken);
            return JsonSerializer.Deserialize<ScraperHealthDashboard>(json, JsonOptions);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to read latest health report from {Path}", LatestReportPath);
            return null;
        }
    }
}
