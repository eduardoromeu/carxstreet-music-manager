using System.Text.Json;

namespace CarXStreetMusicManager.Core.Services;

public sealed class JsonStore<T> where T : class, new()
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _path;

    public JsonStore(string path)
    {
        _path = path;
    }

    public T Load()
    {
        if (!File.Exists(_path))
        {
            return new T();
        }

        var json = File.ReadAllText(_path);
        return JsonSerializer.Deserialize<T>(json, Options) ?? new T();
    }

    public void Save(T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var json = JsonSerializer.Serialize(value, Options);
        File.WriteAllText(_path, json);
    }
}
