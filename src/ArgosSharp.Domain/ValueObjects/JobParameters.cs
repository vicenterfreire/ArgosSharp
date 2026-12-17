namespace ArgosSharp.Domain.ValueObjects
{
    public sealed class JobParameters
    {
        public string Query { get; init; } = null!;
        public IReadOnlyCollection<string> Sources { get; init; } = null!;
        public int Depth { get; init; }

        private JobParameters() { }

        public JobParameters(string query, IReadOnlyCollection<string> sources, int depth)
        {
            ArgumentNullException.ThrowIfNull(query, nameof(query));

            ArgumentNullException.ThrowIfNull(sources);
            ArgumentOutOfRangeException.ThrowIfZero(sources.Count, nameof(sources));

            ArgumentOutOfRangeException.ThrowIfLessThan(depth, 1, nameof(depth));

            Query = query;
            Sources = sources;
            Depth = depth;
        }
    }
}
