using System.Text.Json;
using KeyForge.Config;
using KeyForge.Config.Models;

namespace KeyForge.Tests;

public class ConfigLoaderTests : IDisposable
{
    private readonly string _tempFile;

    public ConfigLoaderTests()
    {
        _tempFile = Path.GetTempFileName();
    }

    [Fact]
    public void Load_ReadsProfileName()
    {
        WriteConfig(new KeyForgeConfig { ProfileName = "Gaming" });
        var loader = new ConfigLoader(_tempFile);
        var config = loader.Load(watchForChanges: false);

        Assert.Equal("Gaming", config.ProfileName);
        loader.Dispose();
    }

    [Fact]
    public void Load_PopulatesRemaps()
    {
        WriteConfig(new KeyForgeConfig
        {
            Remaps = new() { ["0x39"] = "0x04" },
        });
        var loader = new ConfigLoader(_tempFile);
        var config = loader.Load(watchForChanges: false);

        Assert.Single(config.Remaps);
        Assert.Equal("0x04", config.Remaps["0x39"]);
        loader.Dispose();
    }

    [Fact]
    public void Load_ThrowsWhenFileNotFound()
    {
        var loader = new ConfigLoader("/tmp/does-not-exist-keyforge-test.json");
        Assert.Throws<FileNotFoundException>(() => loader.Load(watchForChanges: false));
        loader.Dispose();
    }

    private void WriteConfig(KeyForgeConfig config)
    {
        var json = JsonSerializer.Serialize(config);
        File.WriteAllText(_tempFile, json);
    }

    public void Dispose()
    {
        if (File.Exists(_tempFile))
            File.Delete(_tempFile);
    }
}
