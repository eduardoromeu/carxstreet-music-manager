using CarXStreetMusicManager.Core.Models;

namespace CarXStreetMusicManager.Core.Services;

public sealed class ImportService
{
    private readonly CustomMusicScanner _scanner = new();
    private readonly DuplicateAnalyzer _duplicates = new();
    private readonly LinkService _links = new();

    public ImportResult Apply(ImportRequest request)
    {
        var customMusic = PathUtil.Normalize(request.CustomMusicPath);
        var scan = _scanner.Scan(customMusic);
        var groups = _duplicates.FindDuplicates(scan);
        var warnings = new List<string>();
        var canonicalByName = ChooseCanonicalFiles(scan, groups, request, warnings);

        var libraryPath = request.LibraryMode == LibraryMode.ExternalLibrary
            ? PathUtil.Normalize(request.LibraryPath ?? throw new InvalidOperationException("Library path is required."))
            : customMusic;

        if (request.LibraryMode == LibraryMode.ExternalLibrary)
        {
            Directory.CreateDirectory(libraryPath);
        }

        var catalog = new CatalogDocument();
        var processedSources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var pair in canonicalByName)
        {
            var fileName = pair.Key;
            var canonical = pair.Value;
            var situations = scan.Entries
                .Where(e => e.FileName.Equals(fileName, StringComparison.OrdinalIgnoreCase))
                .Select(e => e.Situation)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var sourcePath = canonical;
            if (request.LibraryMode == LibraryMode.ExternalLibrary)
            {
                sourcePath = MoveToLibrary(canonical, libraryPath, fileName, warnings);
            }

            processedSources.Add(PathUtil.Normalize(sourcePath));
            catalog.Tracks.Add(new TrackRecord
            {
                FileName = fileName,
                SourcePath = sourcePath,
                Situations = situations
            });

            foreach (var situation in situations)
            {
                PlaceInSituation(customMusic, situation, fileName, sourcePath, request.LibraryMode);
            }
        }

        if (request.DuplicateDecision == DuplicateDecision.KeepCopies)
        {
            foreach (var leftover in scan.Entries.Where(e => e.Kind == MusicEntryKind.RealFile))
            {
                if (canonicalByName.TryGetValue(leftover.FileName, out var canonical) &&
                    PathUtil.EqualsPath(canonical, leftover.Path))
                {
                    continue;
                }

                if (catalog.Tracks.Any(t => PathUtil.EqualsPath(t.SourcePath, leftover.Path)))
                {
                    continue;
                }

                var sourcePath = leftover.Path;
                if (request.LibraryMode == LibraryMode.ExternalLibrary)
                {
                    var uniqueName = MakeUniqueName(libraryPath, leftover.FileName, leftover.Situation);
                    sourcePath = MoveToLibrary(leftover.Path, libraryPath, uniqueName, warnings);
                    PlaceInSituation(customMusic, leftover.Situation, leftover.FileName, sourcePath, request.LibraryMode);
                }

                catalog.Tracks.Add(new TrackRecord
                {
                    FileName = leftover.FileName,
                    SourcePath = sourcePath,
                    Situations = [leftover.Situation]
                });
            }
        }

        catalog.Tracks = catalog.Tracks
            .OrderBy(t => t.FileName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new ImportResult
        {
            Catalog = catalog,
            LibraryPath = libraryPath,
            LibraryMode = request.LibraryMode,
            Warnings = warnings
        };
    }

    private Dictionary<string, string> ChooseCanonicalFiles(
        ScanResult scan,
        IReadOnlyList<DuplicateGroup> groups,
        ImportRequest request,
        List<string> warnings)
    {
        var canonical = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var duplicateNames = groups.Select(g => g.FileName).ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in scan.Entries.Where(e => e.Kind == MusicEntryKind.RealFile))
        {
            if (duplicateNames.Contains(entry.FileName))
            {
                continue;
            }

            canonical[entry.FileName] = entry.Path;
        }

        foreach (var group in groups)
        {
            if (!group.SameContent)
            {
                if (!request.ConflictChoices.TryGetValue(group.FileName, out var chosen) ||
                    group.Files.All(f => !PathUtil.EqualsPath(f.Path, chosen)))
                {
                    throw new InvalidOperationException($"Conflict for '{group.FileName}' needs a chosen source file.");
                }

                canonical[group.FileName] = chosen;
                if (request.DuplicateDecision == DuplicateDecision.UnifyIdentical)
                {
                    warnings.Add($"Kept chosen file for conflicting copies of '{group.FileName}'.");
                }

                continue;
            }

            if (request.DuplicateDecision == DuplicateDecision.KeepCopies)
            {
                var preferred = PreferStreetBeat(group.Files);
                canonical[group.FileName] = preferred.Path;
                continue;
            }

            canonical[group.FileName] = PreferStreetBeat(group.Files).Path;
        }

        foreach (var link in scan.Entries.Where(e => e.Kind is MusicEntryKind.SymbolicLink or MusicEntryKind.BrokenLink))
        {
            if (canonical.ContainsKey(link.FileName))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(link.ResolvedPath) && File.Exists(link.ResolvedPath))
            {
                canonical[link.FileName] = link.ResolvedPath;
            }
        }

        return canonical;
    }

    private void PlaceInSituation(string customMusic, string situation, string fileName, string sourcePath, LibraryMode mode)
    {
        var destination = Path.Combine(customMusic, situation, fileName);
        if (PathUtil.EqualsPath(destination, sourcePath))
        {
            return;
        }

        if (File.Exists(destination) || new FileInfo(destination).LinkTarget is not null)
        {
            var info = new FileInfo(destination);
            var isLink = !string.IsNullOrWhiteSpace(info.LinkTarget);
            if (!isLink && mode == LibraryMode.KeepOriginal && PathUtil.EqualsPath(destination, sourcePath))
            {
                return;
            }

            _links.DeleteLinkOrFile(destination, allowRealFile: true);
        }

        _links.CreateAbsoluteFileLink(destination, sourcePath);
    }

    private static MusicEntry PreferStreetBeat(IReadOnlyList<MusicEntry> files) =>
        files.FirstOrDefault(f => f.Situation == GameSituations.RadioStreetBeat) ?? files[0];

    private static string MoveToLibrary(string source, string libraryPath, string fileName, List<string> warnings)
    {
        var destination = Path.Combine(libraryPath, fileName);
        if (PathUtil.EqualsPath(source, destination))
        {
            return destination;
        }

        if (File.Exists(destination))
        {
            if (FileHash.ComputeSha256(source) == FileHash.ComputeSha256(destination))
            {
                File.Delete(source);
                return destination;
            }

            destination = Path.Combine(libraryPath, MakeUniqueName(libraryPath, fileName, "copy"));
            warnings.Add($"Library already had a different '{fileName}'. Saved as '{Path.GetFileName(destination)}'.");
        }

        Directory.CreateDirectory(libraryPath);
        File.Move(source, destination);
        return destination;
    }

    private static string MakeUniqueName(string folder, string fileName, string suffix)
    {
        var name = Path.GetFileNameWithoutExtension(fileName);
        var ext = Path.GetExtension(fileName);
        var candidate = $"{name} ({suffix}){ext}";
        var index = 2;
        while (File.Exists(Path.Combine(folder, candidate)))
        {
            candidate = $"{name} ({suffix} {index}){ext}";
            index++;
        }

        return candidate;
    }
}
