namespace CarXStreetMusicManager.Core.Services;

public sealed class LinkService
{
    public void CreateAbsoluteFileLink(string linkPath, string targetPath)
    {
        var fullTarget = Path.GetFullPath(targetPath);
        if (!File.Exists(fullTarget))
        {
            throw new FileNotFoundException("Cannot create a symbolic link because the source file is missing.", fullTarget);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(linkPath)!);

        if (PathExists(linkPath))
        {
            var existing = new FileInfo(linkPath);
            if (!string.IsNullOrWhiteSpace(existing.LinkTarget))
            {
                var resolved = ResolveLink(existing);
                if (PathUtil.EqualsPath(resolved, fullTarget))
                {
                    return;
                }
            }

            DeleteLinkOrFile(linkPath, allowRealFile: false);
        }

        File.CreateSymbolicLink(linkPath, fullTarget);
        var created = new FileInfo(linkPath);
        if (string.IsNullOrWhiteSpace(created.LinkTarget) && !File.Exists(linkPath))
        {
            throw new IOException($"Failed to create symbolic link '{linkPath}'.");
        }
    }

    public void DeleteLink(string linkPath)
    {
        if (!PathExists(linkPath))
        {
            return;
        }

        var info = new FileInfo(linkPath);
        if (string.IsNullOrWhiteSpace(info.LinkTarget))
        {
            throw new InvalidOperationException($"'{linkPath}' is a real file, not a symbolic link.");
        }

        File.Delete(linkPath);
    }

    public void DeleteLinkOrFile(string path, bool allowRealFile)
    {
        if (!PathExists(path))
        {
            return;
        }

        var info = new FileInfo(path);
        var isLink = !string.IsNullOrWhiteSpace(info.LinkTarget);
        if (!isLink && !allowRealFile)
        {
            throw new InvalidOperationException($"Refusing to delete real file '{path}'.");
        }

        File.Delete(path);
    }

    public static string? ResolveLink(FileInfo info)
    {
        if (string.IsNullOrWhiteSpace(info.LinkTarget))
        {
            return info.Exists ? info.FullName : null;
        }

        return Path.IsPathRooted(info.LinkTarget)
            ? Path.GetFullPath(info.LinkTarget)
            : Path.GetFullPath(Path.Combine(info.DirectoryName!, info.LinkTarget));
    }

    private static bool PathExists(string path)
    {
        try
        {
            var info = new FileInfo(path);
            return info.Exists || info.LinkTarget is not null || File.Exists(path);
        }
        catch
        {
            return File.Exists(path);
        }
    }
}
