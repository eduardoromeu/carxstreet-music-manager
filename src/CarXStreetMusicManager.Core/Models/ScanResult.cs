namespace CarXStreetMusicManager.Core.Models;

public sealed class ScanResult
{
    public required string CustomMusicPath { get; init; }
    public List<MusicEntry> Entries { get; init; } = [];
    public List<string> MissingFolders { get; init; } = [];
    public List<string> UnsupportedFiles { get; init; } = [];

    public int RealFileCount => Entries.Count(e => e.Kind == MusicEntryKind.RealFile);
    public int LinkCount => Entries.Count(e => e.Kind == MusicEntryKind.SymbolicLink);
    public int BrokenLinkCount => Entries.Count(e => e.Kind == MusicEntryKind.BrokenLink);
}
