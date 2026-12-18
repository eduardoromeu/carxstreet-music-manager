namespace CarXStreetMusicManager.Core.Models;

public sealed class HealthIssue
{
    public required HealthIssueKind Kind { get; init; }
    public string? TrackId { get; init; }
    public string? FileName { get; init; }
    public string? Situation { get; init; }
    public string? Path { get; init; }
    public string? Detail { get; init; }

    public bool IsProblem => Kind != HealthIssueKind.Ok;
}
