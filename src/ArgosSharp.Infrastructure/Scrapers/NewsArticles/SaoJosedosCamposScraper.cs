using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using ArgosSharp.Application.Interfaces.Fetcher;
using ArgosSharp.Application.Interfaces.Parser;
using ArgosSharp.Application.Interfaces.Scrapers;
using ArgosSharp.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace ArgosSharp.Infrastructure.Scrapers.NewsArticles;

public class SaoJosedosCamposScraper(
    IHttpFetcher fetcher,
    IHtmlParser parser,
    ILogger<SaoJosedosCamposScraper> logger) : INewsArticlesScrapers
{
    private const string BaseUrl = "https://www.sjc.sp.gov.br/noticias";
    private const string NewsSelector = "div#listaNoticias > div[class*='noticia-']";
    private const string ArticleLinkSelector = "a[href*='/noticias/']";

    private static readonly Regex NewsUrlPattern = new(
        @"/noticias/(?<year>\d{4})/(?<month>[^/]+)/(?<day>\d{2})/",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Dictionary<string, int> Months = new(StringComparer.OrdinalIgnoreCase)
    {
        ["janeiro"] = 1,
        ["fevereiro"] = 2,
        ["marco"] = 3,
        ["março"] = 3,
        ["abril"] = 4,
        ["maio"] = 5,
        ["junho"] = 6,
        ["julho"] = 7,
        ["agosto"] = 8,
        ["setembro"] = 9,
        ["outubro"] = 10,
        ["novembro"] = 11,
        ["dezembro"] = 12
    };

    public string Name { get; set; } = "sao_jose_dos_campos";

    public async Task<List<NewsArticle>> ProcessScraperAsync(string searchTerm, int depth)
    {
        logger.LogInformation("Starting news search in São José dos Campos for {SearchTerm}", searchTerm);
        logger.LogDebug("Depth {Depth} is not implemented yet for {Source}", depth, Name);

        var termParsed = WebUtility.UrlEncode(searchTerm);
        var html = await fetcher.GetStringAsync($"{BaseUrl}/?pesquisa={termParsed}");

        var news = parser.QueryHtmls(html, NewsSelector).ToList();
        logger.LogInformation("Found {NewsCount} news in {Source}", news.Count, Name);

        return [.. news.Select(Map).OfType<NewsArticle>()];
    }

    private NewsArticle? Map(string html)
    {
        var link = parser.QueryAttribute(html, ArticleLinkSelector, "href");
        if (string.IsNullOrWhiteSpace(link))
        {
            logger.LogWarning("Skipping news without a link in {Source}", Name);
            return null;
        }

        if (!TryParseDate(link, out var dateTime))
        {
            logger.LogWarning("Skipping news with an unparseable date in link {Link}", link);
            return null;
        }

        var title = parser.QueryAttribute(html, ArticleLinkSelector, "title")
                    ?? parser.QueryText(html, "h3")
                    ?? "No title";

        return new NewsArticle(
            title: title,
            dateTime: dateTime,
            year: dateTime.Year,
            link: link,
            @abstract: string.Empty,
            source: Name);
    }

    private static bool TryParseDate(string link, out DateTime dateTime)
    {
        dateTime = default;

        var match = NewsUrlPattern.Match(link);
        if (!match.Success)
            return false;

        var yearValue = match.Groups["year"].Value;
        var monthValue = match.Groups["month"].Value;
        var dayValue = match.Groups["day"].Value;

        if (!int.TryParse(yearValue, NumberStyles.None, CultureInfo.InvariantCulture, out var year) ||
            !int.TryParse(dayValue, NumberStyles.None, CultureInfo.InvariantCulture, out var day) ||
            !Months.TryGetValue(monthValue, out var month))
            return false;

        var isoDate = string.Create(CultureInfo.InvariantCulture, $"{year:0000}-{month:00}-{day:00}");
        return DateTime.TryParseExact(
            isoDate,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out dateTime);
    }
}
