using System.Text.Json;

namespace ClassicSudoku.Services.Persistence;

/// <summary>Tiny atomic JSON file store in the app's private data directory (never leaves the device).</summary>
public sealed class JsonFileStore<T> where T : class
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = false };
    private readonly string _path;
    private readonly object _gate = new();

    public JsonFileStore(string fileName) => _path = Path.Combine(FileSystem.AppDataDirectory, fileName);

    public T? Load()
    {
        lock (_gate)
        {
            try
            {
                return File.Exists(_path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(_path), Options) : null;
            }
            catch
            {
                return null; // corrupt/partial file: behave as if nothing was saved
            }
        }
    }

    public void Save(T value)
    {
        lock (_gate)
        {
            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(value, Options));
            File.Move(tmp, _path, overwrite: true); // atomic replace: a kill mid-write leaves the old file intact
        }
    }

    public void Delete()
    {
        lock (_gate)
        {
            try { if (File.Exists(_path)) File.Delete(_path); } catch { /* ignore */ }
        }
    }
}
