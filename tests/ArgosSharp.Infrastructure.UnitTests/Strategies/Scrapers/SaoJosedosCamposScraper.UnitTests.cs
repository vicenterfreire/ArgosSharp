using ArgosSharp.Application.Interfaces.Fetcher;
using ArgosSharp.Infrastructure.Http.Parser;
using ArgosSharp.Infrastructure.Scrapers.NewsArticles;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArgosSharp.Infrastructure.UnitTests.Strategies.Scrapers;

public class SaoJosedosCamposScraperTests
{
    private const string ObservedHtml = """
        <div id="listaNoticias">
            <div class="noticia-02">
                <div class="noticia-com-foto">
                    <a href="/noticias/2026/dezembro/05/em-clima-de-festa-regiao-leste-recebe-tres-quadras-society/"
                       title="Em clima de festa, região leste recebe três quadras society">
                        <h3>Em clima de festa, região leste recebe três quadras society</h3>
                    </a>
                </div>
            </div>
        </div>
        """;

    [Test]
    public void Name_ShouldUseConfiguredIdentifier()
    {
        var scraper = CreateScraper(new StubFetcher(ObservedHtml), out _);

        scraper.Name.Should().Be("sao_jose_dos_campos");
    }

    [Test]
    public async Task ProcessScraperAsync_ShouldExtractArticleFromObservedHtml()
    {
        var scraper = CreateScraper(new StubFetcher(ObservedHtml), out _);

        var result = await scraper.ProcessScraperAsync("quadras society", 1);

        result.Should().ContainSingle();
        var article = result[0];
        article.Title.Should().Be("Em clima de festa, região leste recebe três quadras society");
        article.DateTime.Should().Be(new DateTime(2026, 12, 5));
        article.Year.Should().Be(2026);
        article.Link.Should().Be("/noticias/2026/dezembro/05/em-clima-de-festa-regiao-leste-recebe-tres-quadras-society/");
        article.Abstract.Should().BeEmpty();
        article.Source.Should().Be("sao_jose_dos_campos");
    }

    [Test]
    public async Task ProcessScraperAsync_ShouldUrlEncodeSearchTerm()
    {
        var scraper = CreateScraper(new StubFetcher(ObservedHtml), out var fetcher);

        await scraper.ProcessScraperAsync("quadras society", 1);

        fetcher.RequestedUrls.Should().ContainSingle()
            .Which.Should().Be("https://www.sjc.sp.gov.br/noticias/?pesquisa=quadras+society");
    }

    [Test]
    public async Task ProcessScraperAsync_WhenDepthIsGreaterThanOne_ShouldNotRequestMorePages()
    {
        var scraper = CreateScraper(new StubFetcher(ObservedHtml), out var fetcher);

        await scraper.ProcessScraperAsync("quadras", 5);

        fetcher.RequestedUrls.Should().ContainSingle();
    }

    [Test]
    public async Task ProcessScraperAsync_WhenNoArticles_ShouldReturnEmpty()
    {
        var scraper = CreateScraper(new StubFetcher("<div id=\"listaNoticias\"></div>"), out _);

        var result = await scraper.ProcessScraperAsync("teste", 1);

        result.Should().BeEmpty();
    }

    [Test]
    public async Task ProcessScraperAsync_WhenUrlHasNoValidDate_ShouldSkipArticle()
    {
        const string html = """
            <div id="listaNoticias">
                <div class="noticia-02">
                    <a href="/noticias/ultimas/noticia-sem-data/" title="Sem data">Sem data</a>
                </div>
            </div>
            """;

        var scraper = CreateScraper(new StubFetcher(html), out _);

        var result = await scraper.ProcessScraperAsync("teste", 1);

        result.Should().BeEmpty();
    }

    private static SaoJosedosCamposScraper CreateScraper(IHttpFetcher fetcher, out StubFetcher stubFetcher)
    {
        stubFetcher = (StubFetcher)fetcher;
        return new SaoJosedosCamposScraper(
            fetcher,
            new AngleSharpHtmlParser(),
            NullLogger<SaoJosedosCamposScraper>.Instance);
    }

    private sealed class StubFetcher(string html) : IHttpFetcher
    {
        public List<string> RequestedUrls { get; } = [];

        public Task<string> GetStringAsync(string url)
        {
            RequestedUrls.Add(url);
            return Task.FromResult(html);
        }

        public Task<string> PostStringAsync(string url, object payload)
        {
            RequestedUrls.Add(url);
            return Task.FromResult(html);
        }
    }
}
