namespace CarXStreetMusicManager.Core.Models;

public sealed class MusicEntry
{
    public required string Situation { get; init; }
    public required string Path { get; init; }
    public required string FileName { get; init; }
    public required MusicEntryKind Kind { get; init; }
    public string? LinkTarget { get; init; }
    public string? ResolvedPath { get; init; }
    public long Size { get; init; }
}
