namespace CarXStreetMusicManager.Core.Models;

public sealed class SymlinkSupportStatus
{
    public bool DeveloperModeEnabled { get; init; }
    public bool CanCreateSymlink { get; init; }
    public string? ErrorMessage { get; init; }
}
