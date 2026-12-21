namespace CarXStreetMusicManager.Core.Models;

// Null leaves the original tag untouched, including multiple performers and pictures.
public sealed record MetadataChanges(
    string? Title = null,
    string? Artist = null,
    string? Album = null,
    byte[]? CoverBytes = null,
    string? CoverMimeType = null)
{
    public bool HasChanges => Title is not null || Artist is not null || Album is not null || CoverBytes is { Length: > 0 };

    public MetadataChanges ForBatch() => this with
    {
        Title = null,
        Artist = string.IsNullOrWhiteSpace(Artist) ? null : Artist,
        Album = string.IsNullOrWhiteSpace(Album) ? null : Album
    };
}
