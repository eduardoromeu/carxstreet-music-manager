namespace CarXStreetMusicManager.Core.Models;

public sealed class TrackMetadata
{
    public string Path { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Artist { get; set; } = string.Empty;
    public string Album { get; set; } = string.Empty;
    public bool HasCover { get; set; }
    public byte[]? CoverBytes { get; set; }
    public string? CoverMimeType { get; set; }
}
