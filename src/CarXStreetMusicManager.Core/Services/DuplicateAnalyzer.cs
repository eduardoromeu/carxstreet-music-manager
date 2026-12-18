using CarXStreetMusicManager.Core.Models;

namespace CarXStreetMusicManager.Core.Services;

public sealed class DuplicateAnalyzer
{
    public IReadOnlyList<DuplicateGroup> FindDuplicates(ScanResult scan)
    {
        return scan.Entries
            .Where(e => e.Kind == MusicEntryKind.RealFile)
            .GroupBy(e => e.FileName, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g =>
            {
                var files = g.ToList();
                var hashes = files
                    .Select(f => FileHash.ComputeSha256(f.Path))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                return new DuplicateGroup
                {
                    FileName = g.Key,
                    Files = files,
                    SameContent = hashes.Count == 1
                };
            })
            .OrderBy(g => g.FileName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
