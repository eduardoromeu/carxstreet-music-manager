using System.Text.RegularExpressions;
using CarXStreetMusicManager.Core.Models;

namespace CarXStreetMusicManager.Core.Services;

public sealed class GameLocator
{
    public string? TryFindGamePath()
    {
        foreach (var library in EnumerateSteamLibraries())
        {
            var candidate = Path.Combine(library, "steamapps", "common", "CarX Street");
            if (IsValidGamePath(candidate))
            {
                return PathUtil.Normalize(candidate);
            }
        }

        foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
        {
            foreach (var relative in new[]
                     {
                         Path.Combine("SteamLibrary", "steamapps", "common", "CarX Street"),
                         Path.Combine("Steam", "steamapps", "common", "CarX Street"),
                         Path.Combine("Program Files (x86)", "Steam", "steamapps", "common", "CarX Street"),
                         Path.Combine("XboxGames", "CarX Street")
                     })
            {
                var candidate = Path.Combine(drive.RootDirectory.FullName, relative);
                if (IsValidGamePath(candidate))
                {
                    return PathUtil.Normalize(candidate);
                }
            }
        }

        return null;
    }

    public bool IsValidGamePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            return false;
        }

        var customMusic = Path.Combine(path, "CustomMusic");
        return Directory.Exists(customMusic) &&
               GameSituations.All.All(folder => Directory.Exists(Path.Combine(customMusic, folder)));
    }

    public bool IsValidCustomMusicPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            return false;
        }

        return GameSituations.All.All(folder => Directory.Exists(Path.Combine(path, folder)));
    }

    public string ResolveCustomMusicPath(string gameOrCustomMusicPath)
    {
        if (IsValidCustomMusicPath(gameOrCustomMusicPath))
        {
            return PathUtil.Normalize(gameOrCustomMusicPath);
        }

        var nested = Path.Combine(gameOrCustomMusicPath, "CustomMusic");
        if (IsValidCustomMusicPath(nested))
        {
            return PathUtil.Normalize(nested);
        }

        throw new DirectoryNotFoundException("CustomMusic folder with the five situation folders was not found.");
    }

    public string? ResolveGamePath(string gameOrCustomMusicPath)
    {
        if (IsValidGamePath(gameOrCustomMusicPath))
        {
            return PathUtil.Normalize(gameOrCustomMusicPath);
        }

        var parent = Directory.GetParent(gameOrCustomMusicPath)?.FullName;
        return parent is not null && IsValidGamePath(parent) ? PathUtil.Normalize(parent) : null;
    }

    private static IEnumerable<string> EnumerateSteamLibraries()
    {
        var results = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var steamRoot in GetSteamRoots())
        {
            results.Add(steamRoot);
            var vdf = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(vdf))
            {
                continue;
            }

            foreach (Match match in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
            {
                var path = match.Groups[1].Value.Replace(@"\\", @"\");
                if (Directory.Exists(path))
                {
                    results.Add(path);
                }
            }
        }

        return results;
    }

    private static IEnumerable<string> GetSteamRoots()
    {
        var roots = new List<string>();
        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        var defaultSteam = Path.Combine(programFilesX86, "Steam");
        if (Directory.Exists(defaultSteam))
        {
            roots.Add(defaultSteam);
        }

        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            var steamPath = key?.GetValue("SteamPath") as string;
            if (!string.IsNullOrWhiteSpace(steamPath) && Directory.Exists(steamPath))
            {
                roots.Add(steamPath);
            }
        }
        catch
        {
            // Registry lookup is optional; drive scanning still runs.
        }

        return roots.Distinct(StringComparer.OrdinalIgnoreCase);
    }
}
