namespace ArgosSharp.Desktop.Health;

public enum ScraperHealthStatus
{
    Unknown = 0,
    Ok = 1,
    SemNoticias = 2,
    Atencao = 3,
    Quebrado = 4
}

public sealed record ScraperHealthCheckDetail(
    string Kind,
    bool Success,
    int? HttpStatusCode,
    bool SelectorPresent,
    int ItemsFound,
    int ArticlesMapped,
    string? Message);

public sealed record ScraperHealthReport(
    string Source,
    string Status,
    string StatusLabel,
    DateTimeOffset CheckedAtUtc,
    int? ItemCount,
    int? LastOkItemCount,
    string? Reason,
    ScraperHealthCheckDetail? StructureCheck,
    ScraperHealthCheckDetail? SearchCheck);

public sealed record ScraperHealthDashboard(
    DateTimeOffset GeneratedAtUtc,
    DateTimeOffset? LastRunAtUtc,
    IReadOnlyList<ScraperHealthReport> Sources);
