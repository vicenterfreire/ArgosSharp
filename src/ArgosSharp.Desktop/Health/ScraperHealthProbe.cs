using System.Net.Http;
using ArgosSharp.Application.Interfaces.Fetcher;
using ArgosSharp.Application.Interfaces.Parser;
using ArgosSharp.Application.Interfaces.Scrapers;
using ArgosSharp.Domain.ValueObjects;
using ArgosSharp.Infrastructure.Mapper;
using Microsoft.Extensions.Logging;

namespace ArgosSharp.Desktop.Health;

public sealed record HealthProbeResult(
    bool Success,
    int? HttpStatusCode,
    bool SelectorPresent,
    int ItemsFound,
    int ArticlesMapped,
    string? Message);

internal interface IScraperHealthProbe
{
    Task<HealthProbeResult> CheckStructureAsync(int depth = 1, CancellationToken cancellationToken = default);
    Task<HealthProbeResult> CheckSearchAsync(string term, int depth = 1, CancellationToken cancellationToken = default);
}

internal static class ScraperHealthProbeFactory
{
    public static IScraperHealthProbe? TryCreate(
        INewsArticlesScrapers scraper,
        IHttpFetcher fetcher,
        IHtmlParser parser,
        ILoggerFactory loggerFactory)
    {
        return scraper.Name?.Trim().ToLowerInvariant() switch
        {
            "sao_jose_dos_campos" => new SaoJosedosCamposHealthProbe(fetcher, parser),
            "sao_sebastiao" => new GenericScraperHealthProbe(
                fetcher, parser, "sao_sebastiao",
                new("https://www.saosebastiao.sp.gov.br/"),
                (baseUrl, _) => $"{baseUrl}/noticia-lista.asp?idTitulo=",
                (baseUrl, term) => $"{baseUrl}/noticia-lista.asp?idTitulo={term}",
                new ScraperSelectors
                {
                    Pagination = "div[id*='news_paging'] > li",
                    News = "div[id*='page-content'] > article",
                    Date = "div[class*='notice-date']",
                    Title = "h2 > a",
                    Abstract = "",
                    Link = "h2 > a",
                    LinkAttribute = "href"
                }),
            "ubatuba" => new GenericScraperHealthProbe(
                fetcher, parser, "ubatuba",
                new("https://www.ubatuba.sp.gov.br/"),
                (baseUrl, _) => $"{baseUrl}/?s=",
                (baseUrl, term) => $"{baseUrl}/?s={term}",
                new ScraperSelectors
                {
                    Pagination = "ul[class*='pagenavi'] > li",
                    News = "ul[class*='blog-items'] div[class*='search-item-content']",
                    Title = "h3 > a",
                    Link = "h3 > a",
                    LinkAttribute = "href",
                    Abstract = "div[class*='excerpt']",
                    Date = "time"
                }),
            "caraguatatuba" => new GenericScraperHealthProbe(
                fetcher, parser, "caraguatatuba",
                new("https://www.caraguatatuba.sp.gov.br/pmc"),
                (baseUrl, _) => baseUrl,
                (baseUrl, term) => $"{baseUrl}/?s={term}",
                new ScraperSelectors
                {
                    Date = "span[class*='created-at']",
                    Title = "h5 > a",
                    Link = "h5 > a",
                    LinkAttribute = "href",
                    Abstract = "div[class*='news-text'] > p",
                    Pagination = "ul[class*='pagination'] > li",
                    News = "div[id*='latestNews'] > div[class*='row']"
                }),
            _ => null
        };
    }
}

internal sealed class SaoJosedosCamposHealthProbe(IHttpFetcher fetcher, IHtmlParser parser) : IScraperHealthProbe
{
    private const string BaseUrl = "https://www.sjc.sp.gov.br/noticias";
    private const string NewsSelector = "div#listaNoticias > div[class*='noticia-']";
    private const string LinkSelector = "a[href*='/noticias/']";

    public Task<HealthProbeResult> CheckStructureAsync(int depth = 1, CancellationToken cancellationToken = default)
        => CheckAsync(BaseUrl, cancellationToken);

    public Task<HealthProbeResult> CheckSearchAsync(string term, int depth = 1, CancellationToken cancellationToken = default)
    {
        var encoded = Uri.EscapeDataString(term);
        return CheckAsync($"{BaseUrl}/?pesquisa={encoded}", cancellationToken);
    }

    private async Task<HealthProbeResult> CheckAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var html = await fetcher.GetStringAsync(url);
            var cards = parser.QueryHtmls(html, NewsSelector).ToList();
            var mapped = 0;
            foreach (var card in cards)
            {
                var link = parser.QueryAttribute(card, LinkSelector, "href");
                var title = parser.QueryAttribute(card, LinkSelector, "title") ?? parser.QueryText(card, "h3");
                if (!string.IsNullOrWhiteSpace(link) && !string.IsNullOrWhiteSpace(title) && LooksLikeSjcDate(link))
                    mapped++;
            }

            var success = cards.Count > 0 && mapped > 0;
            var message = success ? null : cards.Count == 0 ? "Seletor raiz não encontrou cards." : "Cards encontrados, mas nenhum artigo válido foi mapeado.";
            return new HealthProbeResult(success, 200, cards.Count > 0, cards.Count, mapped, message);
        }
        catch (HttpRequestException ex)
        {
            return new HealthProbeResult(false, (int?)ex.StatusCode, false, 0, 0, ex.Message);
        }
        catch (Exception ex)
        {
            return new HealthProbeResult(false, null, false, 0, 0, ex.Message);
        }
    }

    private static bool LooksLikeSjcDate(string link)
        => System.Text.RegularExpressions.Regex.IsMatch(link, @"/noticias/\d{4}/[^/]+/\d{2}/", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
}

internal sealed class GenericScraperHealthProbe(
    IHttpFetcher fetcher,
    IHtmlParser parser,
    string source,
    Uri baseUrl,
    Func<string, string, string> structureUrl,
    Func<string, string, string> searchUrl,
    ScraperSelectors selectors) : IScraperHealthProbe
{
    public Task<HealthProbeResult> CheckStructureAsync(int depth = 1, CancellationToken cancellationToken = default)
        => CheckAsync(structureUrl(baseUrl.ToString().TrimEnd('/'), string.Empty), cancellationToken);

    public Task<HealthProbeResult> CheckSearchAsync(string term, int depth = 1, CancellationToken cancellationToken = default)
        => CheckAsync(searchUrl(baseUrl.ToString().TrimEnd('/'), Uri.EscapeDataString(term)), cancellationToken);

    private async Task<HealthProbeResult> CheckAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var html = await fetcher.GetStringAsync(url);
            var cards = parser.QueryHtmls(html, selectors.News).ToList();
            var mapped = 0;
            foreach (var card in cards)
            {
                try
                {
                    var article = NewsMapper.Map(card, parser, selectors, source);
                    if (!string.IsNullOrWhiteSpace(article.Title) && !string.IsNullOrWhiteSpace(article.Link) && article.DateTime != default)
                        mapped++;
                }
                catch
                {
                    // ignore individual mapping failure
                }
            }

            var success = cards.Count > 0 && mapped > 0;
            var message = success ? null : cards.Count == 0 ? "Seletor raiz não encontrou cards." : "Cards encontrados, mas nenhum artigo válido foi mapeado.";
            return new HealthProbeResult(success, 200, cards.Count > 0, cards.Count, mapped, message);
        }
        catch (HttpRequestException ex)
        {
            return new HealthProbeResult(false, (int?)ex.StatusCode, false, 0, 0, ex.Message);
        }
        catch (Exception ex)
        {
            return new HealthProbeResult(false, null, false, 0, 0, ex.Message);
        }
    }
}
