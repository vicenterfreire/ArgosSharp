using ArgosSharp.Application.Interfaces.Parser;
using ArgosSharp.Infrastructure.Http.Parser;
using FluentAssertions;
using Moq;

namespace ArgosSharp.Infrastructure.UnitTests.Http.Parser
{
    public class AngleSharpHtmlParserTests
    {
        private IHtmlParser _htmlParser;

        [SetUp]
        public void SetUp()
        {
            _htmlParser = new AngleSharpHtmlParser();
        }

        [Test]
        public void QueryText_WhenValidSelector_ReturnsText()
        {
            // Arrange
            var html = "<html><body><h1>Hello World</h1></body></html>";
            var selector = "h1";
            var expected = "Hello World";

            // Act
            var result = _htmlParser.QueryText(html, selector);

            // Assert
            result.Should().Be(expected);
        }

        [Test]
        public void QueryTexts_WhenMultipleElements_ReturnsAllTexts()
        {
            // Arrange
            var html = @"
                <html>
                    <body>
                        <p>Item 1</p>
                        <p>Item 2</p>
                        <p>Item 3</p>
                    </body>
                </html>";

            var selector = "p";

            // Act
            var result = _htmlParser.QueryTexts(html, selector);

            // Assert
            result.Should().BeEqualTo(["Item 1", "Item 2", "Item 3"]);
        }

        [Test]
        public void QueryText_WhenSelectorNotFound_ReturnsNull()
        {
            // Arrange
            var html = "<html><body></body></html>";

            // Act
            var result = _htmlParser.QueryText(html, "h1");

            // Assert
            result.Should().Be(null);
        }

        [Test]
        public void QueryText_ShouldTrimText()
        {
            // Arrange
            var html = "<h1>   Hello   </h1>";

            // Act
            var result = _htmlParser.QueryText(html, "h1");

            // Assert
            result.Should().Be("Hello");
        }

        [Test]
        public void QueryText_WhenSelectorIsEmpty_ReturnsNull()
        {
            var result = _htmlParser.QueryText("<p>text</p>", string.Empty);

            result.Should().BeNull();
        }

        [Test]
        public void QueryTexts_WhenSelectorIsEmpty_ReturnsEmpty()
        {
            var result = _htmlParser.QueryTexts("<p>text</p>", string.Empty);

            result.Should().BeEmpty();
        }

        [Test]
        public void QueryAttribute_WhenValidSelector_ReturnsAttribute()
        {
            var html = "<a href='https://example.com'>Example</a>";

            var result = _htmlParser.QueryAttribute(html, "a", "href");

            result.Should().Be("https://example.com");
        }

        [Test]
        public void QueryAttribute_WhenAttributeIsMissing_ReturnsNull()
        {
            var html = "<a>Example</a>";

            var result = _htmlParser.QueryAttribute(html, "a", "href");

            result.Should().BeNull();
        }

        [Test]
        public void QueryHtmls_WhenMultipleElements_ReturnsOuterHtml()
        {
            var html = "<div class='card'><h1>One</h1></div><div class='card'><h1>Two</h1></div>";

            var result = _htmlParser.QueryHtmls(html, "div.card").ToList();

            result.Should().HaveCount(2);
            result[0].Should().Contain("<h1>One</h1>");
            result[1].Should().Contain("<h1>Two</h1>");
        }
    }
}
