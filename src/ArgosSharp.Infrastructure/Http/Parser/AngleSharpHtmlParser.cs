using AngleSharp.Html.Parser;
using ArgoSharp = ArgosSharp.Application.Interfaces.Parser;

namespace ArgosSharp.Infrastructure.Http.Parser
{
    public class AngleSharpHtmlParser : ArgoSharp.IHtmlParser
    {
        private readonly HtmlParser _htmlParser = new();

        /// <inheritdoc cref="ArgoSharp.IHtmlParser" />
        public string? QueryText(string html, string selector)
        {
            if (string.IsNullOrWhiteSpace(selector))
                return null;

            var document = _htmlParser.ParseDocument(html);
            return document.QuerySelector(selector)?.TextContent.Trim();
        }

        /// <inheritdoc cref="ArgoSharp.IHtmlParser" />
        public string? QueryAttribute(string html, string selector, string attributeName)
        {
            if (string.IsNullOrWhiteSpace(selector) || string.IsNullOrWhiteSpace(attributeName))
                return null;

            var document = _htmlParser.ParseDocument(html);
            return document.QuerySelector(selector)?.GetAttribute(attributeName)?.Trim();
        }

        /// <inheritdoc cref="ArgoSharp.IHtmlParser" />
        public IEnumerable<string> QueryHtmls(string html, string selector)
        {
            if (string.IsNullOrWhiteSpace(selector))
                return [];

            var document = _htmlParser.ParseDocument(html);
            return document.QuerySelectorAll(selector).Select(x => x.OuterHtml);
        }

        /// <inheritdoc cref="ArgoSharp.IHtmlParser" />
        public IEnumerable<string> QueryTexts(string html, string selector)
        {
            if (string.IsNullOrWhiteSpace(selector))
                return [];

            var document = _htmlParser.ParseDocument(html);
            return document.QuerySelectorAll(selector).Select(x => x.TextContent.Trim());
        }
    }
}
