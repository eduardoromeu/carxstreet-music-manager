namespace CarXStreetMusicManager.Core.Models;

public sealed class TrackRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string FileName { get; set; } = string.Empty;
    public string SourcePath { get; set; } = string.Empty;
    public List<string> Situations { get; set; } = [];
}
