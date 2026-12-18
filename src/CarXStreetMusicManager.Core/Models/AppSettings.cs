namespace CarXStreetMusicManager.Core.Models;

public sealed class AppSettings
{
    public string? GamePath { get; set; }
    public string? CustomMusicPath { get; set; }
    public string? LibraryPath { get; set; }
    public LibraryMode LibraryMode { get; set; } = LibraryMode.KeepOriginal;
    public string? Language { get; set; }
    public bool SetupCompleted { get; set; }
}
