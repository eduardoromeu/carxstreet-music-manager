namespace CarXStreetMusicManager.Core.Models;

public sealed class DuplicateGroup
{
    public required string FileName { get; init; }
    public required IReadOnlyList<MusicEntry> Files { get; init; }
    public required bool SameContent { get; init; }
}
