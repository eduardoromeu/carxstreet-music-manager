using CarXStreetMusicManager.Core.Models;
using Microsoft.Win32;

namespace CarXStreetMusicManager.Core.Services;

public sealed class SymlinkSupport
{
    public SymlinkSupportStatus Check()
    {
        var developerMode = IsDeveloperModeEnabled();
        var probeDir = Path.Combine(Path.GetTempPath(), "CarXStreetMusicManager");
        Directory.CreateDirectory(probeDir);
        var source = Path.Combine(probeDir, "symlink-probe-src.txt");
        var link = Path.Combine(probeDir, "symlink-probe-dst.txt");

        try
        {
            File.WriteAllText(source, "probe");
            if (File.Exists(link) || Directory.Exists(link))
            {
                File.Delete(link);
            }

            File.CreateSymbolicLink(link, source);
            var created = new FileInfo(link).LinkTarget is not null || File.Exists(link);
            return new SymlinkSupportStatus
            {
                DeveloperModeEnabled = developerMode,
                CanCreateSymlink = created,
                ErrorMessage = created ? null : "Symbolic link was not created."
            };
        }
        catch (Exception ex)
        {
            return new SymlinkSupportStatus
            {
                DeveloperModeEnabled = developerMode,
                CanCreateSymlink = false,
                ErrorMessage = ex.Message
            };
        }
        finally
        {
            TryDelete(link);
            TryDelete(source);
        }
    }

    public static bool IsDeveloperModeEnabled()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock");
            var value = key?.GetValue("AllowDevelopmentWithoutDevLicense");
            return value is int enabled && enabled == 1;
        }
        catch
        {
            return false;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path) || new FileInfo(path).Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Probe cleanup is best-effort.
        }
    }
}
