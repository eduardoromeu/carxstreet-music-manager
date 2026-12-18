namespace CarXStreetMusicManager.Core.Models;

public sealed class ImportResult
{
    public required CatalogDocument Catalog { get; init; }
    public required string LibraryPath { get; init; }
    public required LibraryMode LibraryMode { get; init; }
    public List<string> Warnings { get; init; } = [];
}
