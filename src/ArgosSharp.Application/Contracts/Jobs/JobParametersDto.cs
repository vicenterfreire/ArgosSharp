namespace ArgosSharp.Application.Contracts.Jobs;

public sealed class JobParametersDto
{
    public string Query { get; init; } = null!;
    public IReadOnlyCollection<string> Sources { get; init; } = null!;
    public int Depth { get; init; }
}