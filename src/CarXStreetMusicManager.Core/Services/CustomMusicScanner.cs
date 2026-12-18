using CarXStreetMusicManager.Core.Models;

namespace CarXStreetMusicManager.Core.Services;

public sealed class CustomMusicScanner
{
    public ScanResult Scan(string customMusicPath)
    {
        var result = new ScanResult { CustomMusicPath = PathUtil.Normalize(customMusicPath) };

        foreach (var situation in GameSituations.All)
        {
            var folder = Path.Combine(customMusicPath, situation);
            if (!Directory.Exists(folder))
            {
                result.MissingFolders.Add(situation);
                continue;
            }

            foreach (var file in Directory.EnumerateFiles(folder))
            {
                if (!GameSituations.IsSupportedAudio(file))
                {
                    result.UnsupportedFiles.Add(file);
                    continue;
                }

                result.Entries.Add(ReadEntry(situation, file));
            }
        }

        return result;
    }

    public static MusicEntry ReadEntry(string situation, string file)
    {
        var info = new FileInfo(file);
        var linkTarget = info.LinkTarget;
        if (!string.IsNullOrWhiteSpace(linkTarget))
        {
            var resolved = Path.IsPathRooted(linkTarget)
                ? Path.GetFullPath(linkTarget)
                : Path.GetFullPath(Path.Combine(info.DirectoryName!, linkTarget));
            var exists = File.Exists(resolved);
            return new MusicEntry
            {
                Situation = situation,
                Path = info.FullName,
                FileName = info.Name,
                Kind = exists ? MusicEntryKind.SymbolicLink : MusicEntryKind.BrokenLink,
                LinkTarget = linkTarget,
                ResolvedPath = resolved,
                Size = exists ? new FileInfo(resolved).Length : 0
            };
        }

        return new MusicEntry
        {
            Situation = situation,
            Path = info.FullName,
            FileName = info.Name,
            Kind = MusicEntryKind.RealFile,
            ResolvedPath = info.FullName,
            Size = info.Exists ? info.Length : 0
        };
    }
}
