namespace CarXStreetMusicManager.Core.Services;

public static class AppDataPaths
{
    public static string Root =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CarXStreetMusicManager");

    public static string SettingsFile => Path.Combine(Root, "settings.json");
    public static string CatalogFile => Path.Combine(Root, "catalog.json");
}
