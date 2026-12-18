namespace CarXStreetMusicManager.Core.Tests;

internal static class TestAudio
{
    public static string WriteSilentWav(string path, int milliseconds = 80)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        const int sampleRate = 8000;
        const short channels = 1;
        const short bits = 16;
        var samples = Math.Max(1, sampleRate * milliseconds / 1000);
        var dataSize = samples * channels * (bits / 8);

        using var stream = File.Create(path);
        using var writer = new BinaryWriter(stream);
        writer.Write("RIFF"u8);
        writer.Write(36 + dataSize);
        writer.Write("WAVE"u8);
        writer.Write("fmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write(channels);
        writer.Write(sampleRate);
        writer.Write(sampleRate * channels * (bits / 8));
        writer.Write((short)(channels * (bits / 8)));
        writer.Write(bits);
        writer.Write("data"u8);
        writer.Write(dataSize);
        writer.Write(new byte[dataSize]);
        return path;
    }
}
