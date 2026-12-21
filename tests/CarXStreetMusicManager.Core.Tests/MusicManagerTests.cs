using CarXStreetMusicManager.Core.Models;
using CarXStreetMusicManager.Core.Services;

namespace CarXStreetMusicManager.Core.Tests;

public sealed class MusicManagerTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "CarXMusicTests", Guid.NewGuid().ToString("N"));

    public MusicManagerTests()
    {
        Directory.CreateDirectory(_root);
    }

    [Fact]
    public void GameLocator_FindsCustomMusicFolders()
    {
        var custom = CreateCustomMusic();
        var locator = new GameLocator();
        Assert.True(locator.IsValidCustomMusicPath(custom));
        Assert.Equal(Path.GetFullPath(custom), locator.ResolveCustomMusicPath(custom));
    }

    [Fact]
    public void Scanner_ClassifiesRealFilesAndBrokenLinks()
    {
        var custom = CreateCustomMusic();
        var real = TestAudio.WriteSilentWav(Path.Combine(custom, GameSituations.RadioStreetBeat, "song.wav"));
        var missingTarget = Path.Combine(_root, "missing.wav");
        var link = Path.Combine(custom, GameSituations.RaceMusic, "song.wav");
        TryCreateLink(link, missingTarget);

        var scan = new CustomMusicScanner().Scan(custom);
        Assert.Contains(scan.Entries, e => e.Path == real && e.Kind == MusicEntryKind.RealFile);
        if (File.Exists(link) || new FileInfo(link).LinkTarget is not null)
        {
            Assert.Contains(scan.Entries, e => e.FileName == "song.wav" && e.Situation == GameSituations.RaceMusic && e.Kind == MusicEntryKind.BrokenLink);
        }
    }

    [Fact]
    public void DuplicateAnalyzer_DetectsIdenticalCopies()
    {
        var custom = CreateCustomMusic();
        TestAudio.WriteSilentWav(Path.Combine(custom, GameSituations.RadioStreetBeat, "dup.wav"));
        File.Copy(
            Path.Combine(custom, GameSituations.RadioStreetBeat, "dup.wav"),
            Path.Combine(custom, GameSituations.RadioTuning, "dup.wav"));

        var scan = new CustomMusicScanner().Scan(custom);
        var groups = new DuplicateAnalyzer().FindDuplicates(scan);
        Assert.Single(groups);
        Assert.True(groups[0].SameContent);
    }

    [Fact]
    public void Import_UnifiesAndMovesToLibrary()
    {
        var privilege = new SymlinkSupport().Check();
        if (!privilege.CanCreateSymlink)
        {
            return;
        }

        var custom = CreateCustomMusic();
        var library = Path.Combine(_root, "library");
        TestAudio.WriteSilentWav(Path.Combine(custom, GameSituations.RadioStreetBeat, "track.wav"));
        File.Copy(
            Path.Combine(custom, GameSituations.RadioStreetBeat, "track.wav"),
            Path.Combine(custom, GameSituations.RadioShowroom, "track.wav"));

        var result = new ImportService().Apply(new ImportRequest
        {
            CustomMusicPath = custom,
            DuplicateDecision = DuplicateDecision.UnifyIdentical,
            LibraryMode = LibraryMode.ExternalLibrary,
            LibraryPath = library
        });

        Assert.Single(result.Catalog.Tracks);
        var source = result.Catalog.Tracks[0].SourcePath;
        Assert.True(File.Exists(source));
        Assert.StartsWith(Path.GetFullPath(library), Path.GetFullPath(source), StringComparison.OrdinalIgnoreCase);

        var street = new FileInfo(Path.Combine(custom, GameSituations.RadioStreetBeat, "track.wav"));
        var showroom = new FileInfo(Path.Combine(custom, GameSituations.RadioShowroom, "track.wav"));
        Assert.False(string.IsNullOrWhiteSpace(street.LinkTarget));
        Assert.False(string.IsNullOrWhiteSpace(showroom.LinkTarget));
        Assert.True(Path.IsPathRooted(street.LinkTarget));
    }

    [Fact]
    public void HealthChecker_ReportsMissingSourceAndMetadata()
    {
        var custom = CreateCustomMusic();
        var source = TestAudio.WriteSilentWav(Path.Combine(_root, "library", "plain.wav"));
        var settings = new AppSettings
        {
            CustomMusicPath = custom,
            LibraryPath = Path.GetDirectoryName(source),
            LibraryMode = LibraryMode.ExternalLibrary
        };
        var catalog = new CatalogDocument
        {
            Tracks =
            [
                new TrackRecord
                {
                    FileName = "plain.wav",
                    SourcePath = source,
                    Situations = [GameSituations.RadioStreetBeat]
                }
            ]
        };

        var issues = new HealthChecker().Check(settings, catalog);
        Assert.Contains(issues, i => i.Kind == HealthIssueKind.MissingLink);
        Assert.Contains(issues, i => i.Kind is HealthIssueKind.MissingTitle or HealthIssueKind.MissingArtist or HealthIssueKind.MissingCover);
    }

    [Fact]
    public void MetadataService_WritesAndReadsTags()
    {
        var path = TestAudio.WriteSilentWav(Path.Combine(_root, "tagged.wav"));
        var service = new MetadataService();
        service.Write(new TrackMetadata
        {
            Path = path,
            Title = "Night Drive",
            Artist = "Koett",
            Album = "Street"
        });

        var read = service.Read(path);
        Assert.Equal("Night Drive", read.Title);
        Assert.Equal("Koett", read.Artist);
        Assert.Equal("Street", read.Album);
        Assert.Equal("need it, breathe it", service.TitleFromFileName("need it, breathe it [6blrGrLbxo4].mp3"));
    }

    [Fact]
    public void BatchMetadata_ChangesOnlyRequestedFieldsAndNeverOverwritesTitles()
    {
        var service = new MetadataService();
        var paths = new[] { "first.wav", "second.wav", "unselected.wav" }
            .Select(name => TestAudio.WriteSilentWav(Path.Combine(_root, name))).ToArray();
        for (var i = 0; i < paths.Length; i++)
        {
            service.Write(new TrackMetadata
            {
                Path = paths[i], Title = $"Title {i}", Artist = $"Artist {i}", Album = $"Album {i}",
                CoverBytes = [0xff, 0xd8, (byte)i, 0xff, 0xd9]
            });
        }

        var selected = paths[..2];
        var changes = new MetadataChanges(Title: "Do not copy", Artist: " ", Album: "Compilation");
        Assert.Empty(service.ApplyChanges(selected, changes));
        for (var i = 0; i < paths.Length; i++)
        {
            var saved = service.Read(paths[i]);
            Assert.Equal($"Title {i}", saved.Title);
            Assert.Equal($"Artist {i}", saved.Artist);
            Assert.Equal(i == 2 ? "Album 2" : "Compilation", saved.Album);
            Assert.Equal(new byte[] { 0xff, 0xd8, (byte)i, 0xff, 0xd9 }, saved.CoverBytes);
        }

        byte[] cover = [0xff, 0xd8, 42, 0xff, 0xd9];
        Assert.Empty(service.ApplyChanges(selected, new MetadataChanges(Artist: "Band", CoverBytes: cover)));
        foreach (var path in selected)
        {
            var saved = service.Read(path);
            Assert.Equal("Band", saved.Artist);
            Assert.Equal("Compilation", saved.Album);
            Assert.Equal(cover, saved.CoverBytes);
        }
    }

    [Fact]
    public void BatchMetadata_ReportsMissingFilesAndStillUpdatesOtherTracks()
    {
        var service = new MetadataService();
        var missing = Path.Combine(_root, "missing.wav");
        var path = TestAudio.WriteSilentWav(Path.Combine(_root, "available.wav"));
        var failed = service.ApplyChanges([missing, path], new MetadataChanges(Title: "Ignored", Artist: "Band"));

        Assert.Equal(missing, Assert.Single(failed));
        Assert.Equal("Band", service.Read(path).Artist);
        Assert.Empty(service.Read(path).Title);
    }

    [Fact]
    public void MetadataChanges_OnlySingleTrackAllowsTitleChangesAndClearingFields()
    {
        var service = new MetadataService();
        var path = TestAudio.WriteSilentWav(Path.Combine(_root, "single.wav"));
        service.Write(new TrackMetadata { Path = path, Title = "Old", Artist = "Artist", Album = "Old album" });
        var changes = new MetadataChanges(Title: "New", Album: "");
        Assert.False(changes.ForBatch().HasChanges);
        Assert.Empty(service.ApplyChanges([path], changes));
        var saved = service.Read(path);
        Assert.Equal("New", saved.Title);
        Assert.Equal("Artist", saved.Artist);
        Assert.Empty(saved.Album);
    }

    [Fact]
    public void LibraryService_CreatesAndRemovesSituationLink()
    {
        var privilege = new SymlinkSupport().Check();
        if (!privilege.CanCreateSymlink)
        {
            return;
        }

        var custom = CreateCustomMusic();
        var library = Path.Combine(_root, "library");
        Directory.CreateDirectory(library);
        var source = TestAudio.WriteSilentWav(Path.Combine(library, "race.wav"));
        var settings = new AppSettings
        {
            CustomMusicPath = custom,
            LibraryPath = library,
            LibraryMode = LibraryMode.ExternalLibrary
        };
        var catalog = new CatalogDocument();
        var libraryService = new LibraryService();
        var track = libraryService.AddTrack(catalog, settings, source);
        libraryService.SetSituation(catalog, settings, track, GameSituations.RaceMusic, true);

        var link = new FileInfo(Path.Combine(custom, GameSituations.RaceMusic, "race.wav"));
        Assert.False(string.IsNullOrWhiteSpace(link.LinkTarget));

        libraryService.SetSituation(catalog, settings, track, GameSituations.RaceMusic, false);
        Assert.False(File.Exists(link.FullName));
        Assert.True(File.Exists(source));
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, recursive: true);
            }
        }
        catch
        {
            // Temp cleanup is best-effort.
        }
    }

    private string CreateCustomMusic()
    {
        var custom = Path.Combine(_root, "CustomMusic");
        foreach (var situation in GameSituations.All)
        {
            Directory.CreateDirectory(Path.Combine(custom, situation));
        }

        return custom;
    }

    private static void TryCreateLink(string link, string target)
    {
        try
        {
            File.CreateSymbolicLink(link, target);
        }
        catch
        {
            // Privilege may be unavailable in some environments.
        }
    }
}
