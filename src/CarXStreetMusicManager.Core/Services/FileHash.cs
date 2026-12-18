using System.Security.Cryptography;

namespace CarXStreetMusicManager.Core.Services;

public static class FileHash
{
    public static string ComputeSha256(string path)
    {
        using var stream = File.OpenRead(path);
        var hash = SHA256.HashData(stream);
        return Convert.ToHexString(hash);
    }
}
