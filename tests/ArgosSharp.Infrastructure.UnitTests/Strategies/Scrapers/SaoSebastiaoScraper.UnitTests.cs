using ArgosSharp.Application.Interfaces.Fetcher;
using ArgosSharp.Application.Interfaces.Parser;
using ArgosSharp.Infrastructure.Scrapers.NewsArticles;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;

namespace ArgosSharp.Infrastructure.UnitTests.Strategies.Scrapers
{
    public class SaoSebastiaoScraperTests
    {
        private Mock<IHttpFetcher> _fetcherMock;
        private Mock<IHtmlParser> _parserMock;
        private Mock<ILogger<SaoSebastiaoScraper>> _loggerMock;
        private MockRepository _mockRepository;

        private SaoSebastiaoScraper _scraper;

        private const string Html = "<html>";
        private const string NewsHtml = "<news>";

        [SetUp]
        public void Setup()
        {
            _mockRepository = new MockRepository(MockBehavior.Strict);
            _fetcherMock = _mockRepository.Create<IHttpFetcher>();
            _parserMock = _mockRepository.Create<IHtmlParser>();
            _loggerMock = _mockRepository.Create<ILogger<SaoSebastiaoScraper>>();

            _loggerMock.Setup(x => x.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()));

            _scraper = new SaoSebastiaoScraper(
                _loggerMock.Object,
                _fetcherMock.Object,
                _parserMock.Object
            );
        }

        [TearDown]
        public void TearDown()
        {
            _mockRepository.VerifyAll();
        }

        private void SetupFetcher()
        {
            _fetcherMock
                .Setup(x => x.GetStringAsync(It.Is<string>(url =>
                    url.Contains("noticia-lista"))))
                .ReturnsAsync(Html);
        }

        private void SetupPagination(params string[] pages)
        {
            _parserMock
                .Setup(x => x.QueryTexts(Html,
                    It.Is<string>(s => s.Contains("news_paging"))))
                .Returns(pages.ToList());
        }

        private void SetupNews(params string[] news)
        {
            _parserMock
                .Setup(x => x.QueryHtmls(Html,
                    It.Is<string>(s => s.Contains("page-content"))))
                .Returns(news.ToList());
        }

        private void SetupMapping()
        {
            _parserMock
                .Setup(x => x.QueryText(NewsHtml, It.IsAny<string>()))
                .Returns((string _, string selector) =>
                {
                    return selector switch
                    {
                        var s when s.Contains("notice-date") => "01/01/2024",
                        var s when s.Contains(" > a") => "Title test",
                        _ => null
                    };
                });

            _parserMock
                .Setup(x => x.QueryAttribute(NewsHtml, It.IsAny<string>(), It.IsAny<string>()))
                .Returns("http://link.com");
        }

        [Test]
        public async Task ProcessScraperAsync_ShouldReturnFormattedNews()
        {
            // Arrange
            SetupFetcher();
            SetupPagination("1", "2", "3");
            SetupNews(NewsHtml);
            SetupMapping();

            // Act
            var result = await _scraper.ProcessScraperAsync("test", 1);

            // Assert
            result.Should().HaveCount(1);
            result[0].Title.Should().Be("Title test");
            result[0].Source.Should().Be("sao_sebastiao");
        }

        [Test]
        public async Task ProcessScraperAsync_WhenNoPagination_ShouldReturnEmpty()
        {
            // Arrange
            SetupFetcher();
            SetupPagination();
            SetupNews();

            // Act
            var result = await _scraper.ProcessScraperAsync("test", 1);

            // Assert
            result.Should().BeEmpty();
        }

        [Test]
        public async Task ProcessScraperAsync_ShouldCallPaginationUrls()
        {
            // Arrange
            SetupFetcher();
            SetupPagination("1", "2", "3");
            SetupNews(NewsHtml);
            SetupMapping();

            // Act
            var result = await _scraper.ProcessScraperAsync("test", 2);

            // Assert
            result.Should().HaveCount(2);
            _fetcherMock.Verify(x =>
                x.GetStringAsync(It.Is<string>(url => url.Contains("&pg="))),
                Times.AtLeastOnce);
        }

        [Test]
        public async Task ProcessScraperAsync_WhenNoNews_ShouldReturnEmptyList()
        {
            // Arrange
            SetupFetcher();
            SetupPagination("1", "2", "3");
            SetupNews();

            // Act
            var result = await _scraper.ProcessScraperAsync("test", 1);

            // Assert
            result.Should().BeEmpty();
        }

        [Test]
        public async Task ProcessScraperAsync_ShouldUseFallbackValues_WhenMissingFields()
        {
            // Arrange
            SetupFetcher();
            SetupPagination("1", "2", "3");
            SetupNews(NewsHtml);

            _parserMock
                .Setup(x => x.QueryText(NewsHtml, It.IsAny<string>()))
                .Returns((string _, string selector) =>
                {
                    return selector.Contains("notice-date") ? "01/01/2024" : null;
                });

            _parserMock
                .Setup(x => x.QueryAttribute(NewsHtml, It.IsAny<string>(), It.IsAny<string>()))
                .Returns((string?)null);

            // Act
            var result = await _scraper.ProcessScraperAsync("test", 1);

            // Assert
            result[0].Title.Should().Be("No title");
        }

        [Test]
        public async Task ProcessScraperAsync_WhenInvalidDate_ShouldNotThrow()
        {
            // Arrange
            SetupFetcher();
            SetupPagination("1", "2", "3");
            SetupNews(NewsHtml);

            _parserMock
                .Setup(x => x.QueryText(NewsHtml, It.IsAny<string>()))
                .Returns("invalid-date");

            _parserMock
                .Setup(x => x.QueryAttribute(NewsHtml, It.IsAny<string>(), It.IsAny<string>()))
                .Returns((string?)null);

            // Act
            Func<Task> act = () => _scraper.ProcessScraperAsync("test", 1);

            // Assert
            await act.Should().NotThrowAsync();
        }

        [Test]
        public async Task ProcessScraperAsync_WhenFetcherFails_ShouldThrowException()
        {
            // Arrange
            _fetcherMock
                .Setup(x => x.GetStringAsync(It.IsAny<string>()))
                .ThrowsAsync(new Exception("Error"));

            // Act
            Func<Task> act = () => _scraper.ProcessScraperAsync("test", 1);

            // Assert
            await act
                .Should()
                .ThrowAsync<Exception>()
                .WithMessage("Error");
        }
    }
}
