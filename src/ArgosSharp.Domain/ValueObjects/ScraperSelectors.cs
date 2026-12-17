namespace ArgosSharp.Domain.ValueObjects
{
    public class ScraperSelectors
    {
        public string Date { get; init; } = null!;
        public string Title { get; init; } = null!;
        public string Link { get; init; } = null!;
        public string LinkAttribute { get; init; } = "href";
        public string Abstract { get; init; } = null!;
        public string Pagination { get; init; } = null!;
        public string News { get; init; } = null!;
    }
}
