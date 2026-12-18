namespace CarXStreetMusicManager.Core.Models;

public sealed class ImportRequest
{
    public required string CustomMusicPath { get; init; }
    public required DuplicateDecision DuplicateDecision { get; init; }
    public required LibraryMode LibraryMode { get; init; }
    public string? LibraryPath { get; init; }
    public Dictionary<string, string> ConflictChoices { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
