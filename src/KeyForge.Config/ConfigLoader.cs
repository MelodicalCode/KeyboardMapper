using System.Text.Json;
using KeyForge.Config.Models;

namespace KeyForge.Config;

/// <summary>
/// Loads and watches a <c>keymap.json</c> configuration file.
/// Thread-safe: <see cref="Current"/> is replaced atomically.
/// </summary>
public sealed class ConfigLoader : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    private readonly string _filePath;
    private FileSystemWatcher? _watcher;
    private volatile KeyForgeConfig _current = new();

    public ConfigLoader(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("Config file path must not be empty.", nameof(filePath));

        _filePath = Path.GetFullPath(filePath);
    }

    /// <summary>The currently active configuration. Never null after <see cref="Load"/> is called.</summary>
    public KeyForgeConfig Current => _current;

    /// <summary>Raised whenever the config file changes and is successfully reloaded.</summary>
    public event EventHandler<KeyForgeConfig>? ConfigReloaded;

    /// <summary>
    /// Performs the initial load and optionally starts a file watcher for hot-reload.
    /// </summary>
    public KeyForgeConfig Load(bool watchForChanges = true)
    {
        _current = LoadFromDisk();

        if (watchForChanges)
            StartWatcher();

        return _current;
    }

    private KeyForgeConfig LoadFromDisk()
    {
        if (!File.Exists(_filePath))
            throw new FileNotFoundException($"KeyForge config file not found: {_filePath}");

        using var stream = new FileStream(
            _filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite);

        var config = JsonSerializer.Deserialize<KeyForgeConfig>(stream, JsonOptions)
                     ?? throw new InvalidDataException("Config file deserialised to null.");

        return config;
    }

    private void StartWatcher()
    {
        var directory = Path.GetDirectoryName(_filePath)!;
        var filename  = Path.GetFileName(_filePath);

        _watcher = new FileSystemWatcher(directory, filename)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
            EnableRaisingEvents = true,
        };

        _watcher.Changed += OnFileChanged;
    }

    private void OnFileChanged(object sender, FileSystemEventArgs e)
    {
        // Brief delay so the writer can finish flushing the file.
        Thread.Sleep(100);

        try
        {
            var newConfig = LoadFromDisk();
            _current = newConfig;
            ConfigReloaded?.Invoke(this, newConfig);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[KeyForge] Failed to reload config: {ex.Message}");
        }
    }

    public void Dispose()
    {
        _watcher?.Dispose();
    }
}
