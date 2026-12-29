namespace ArgosSharp.Desktop.Health;

/// <summary>
/// Pure classification rules for the daily scraper health check.
/// Structure check is the source of truth for layout/portal failures; the
/// search-term check is informational so "no news for term" is never an error.
/// </summary>
public static class ScraperHealthRule
{
    public static (ScraperHealthStatus status, string? reason) Classify(
        HealthProbeResult structure,
        HealthProbeResult search,
        ScraperHealthReport? previous)
    {
        if (!structure.Success)
        {
            var reason = structure.Message ?? "Falha na checagem de estrutura.";
            if (!structure.SelectorPresent && structure.HttpStatusCode is 200)
                reason = "Seletor raiz ausente ou nenhum artigo válido na listagem base (possível mudança de layout).";
            else if (structure.HttpStatusCode is not null and not 200)
                reason = $"HTTP {(int)structure.HttpStatusCode} na listagem base.";
            return (ScraperHealthStatus.Quebrado, reason);
        }

        if (!search.Success)
        {
            // Portal responded 200 and the base listing is healthy: 0 results for the
            // test term means "no news for that term", never an error or alert.
            if (search.HttpStatusCode is 200)
                return (ScraperHealthStatus.SemNoticias, "Estrutura OK. O termo de teste não retornou notícias (isso não é erro).");
            if (search.HttpStatusCode is not null)
                return (ScraperHealthStatus.Atencao, $"Listagem base OK, mas busca retornou HTTP {(int)search.HttpStatusCode}.");
            return (ScraperHealthStatus.Atencao, search.Message ?? "Listagem base OK, mas a busca de teste falhou.");
        }

        if (previous?.LastOkItemCount is > 3 && structure.ArticlesMapped > 0)
        {
            var dropRatio = (double)structure.ArticlesMapped / previous.LastOkItemCount.Value;
            if (dropRatio <= 0.2)
                return (ScraperHealthStatus.Atencao, $"Estrutura OK, mas quantidade de artigos caiu de {previous.LastOkItemCount} para {structure.ArticlesMapped}.");
        }

        return (ScraperHealthStatus.Ok, null);
    }
}
