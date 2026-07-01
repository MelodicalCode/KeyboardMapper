using System.Text.Json;
using KeyForge.Config;
using KeyForge.Config.Models;
using KeyForge.Core.Models;
using KeyForge.Mapping;

namespace KeyForge.Tests;

public class KeyMapperTests : IDisposable
{
    private readonly string _tempFile;
    private readonly ConfigLoader _loader;

    public KeyMapperTests()
    {
        _tempFile = Path.GetTempFileName();
        WriteConfig(new KeyForgeConfig
        {
            Remaps = new() { ["CapsLock"] = "LeftCtrl" },
        });
        _loader = new ConfigLoader(_tempFile);
        _loader.Load(watchForChanges: false);
    }

    [Fact]
    public void Process_RemapsCapsLockToA_ViaEnumName()
    {
        WriteConfig(new KeyForgeConfig
        {
            Remaps = new() { ["CapsLock"] = "A" }, // CapsLock → A (both are valid KeyCode names)
        });
        _loader.Load(watchForChanges: false);
        var mapper = new KeyMapper(_loader);

        var report = new HidReport();
        report.Keys[0] = KeyCode.CapsLock;

        var results = mapper.Process(report);

        Assert.Single(results);
        Assert.Equal(KeyCode.A, results[0].Keys[0]);
    }

    [Fact]
    public void Process_PassthroughUnmappedKeys()
    {
        var mapper = new KeyMapper(_loader);
        var report = new HidReport();
        report.Keys[0] = KeyCode.A;
        report.Keys[1] = KeyCode.B;

        var results = mapper.Process(report);

        Assert.Single(results);
        Assert.Equal(KeyCode.A, results[0].Keys[0]);
        Assert.Equal(KeyCode.B, results[0].Keys[1]);
    }

    [Fact]
    public void Process_PreservesModifiers()
    {
        var mapper = new KeyMapper(_loader);
        var report = new HidReport
        {
            Modifiers = ModifierKey.LeftShift | ModifierKey.LeftAlt,
        };
        report.Keys[0] = KeyCode.A;

        var results = mapper.Process(report);

        Assert.Equal(ModifierKey.LeftShift | ModifierKey.LeftAlt, results[0].Modifiers);
    }

    [Fact]
    public void Process_HandlesHexRemapKey()
    {
        WriteConfig(new KeyForgeConfig
        {
            Remaps = new() { ["0x39"] = "0x04" }, // CapsLock (0x39) → A (0x04)
        });
        _loader.Load(watchForChanges: false);
        var mapper = new KeyMapper(_loader);

        var report = new HidReport();
        report.Keys[0] = KeyCode.CapsLock; // 0x39

        var results = mapper.Process(report);

        Assert.Equal(KeyCode.A, results[0].Keys[0]); // 0x04
    }

    private void WriteConfig(KeyForgeConfig config)
    {
        var json = JsonSerializer.Serialize(config);
        File.WriteAllText(_tempFile, json);
    }

    public void Dispose()
    {
        _loader.Dispose();
        if (File.Exists(_tempFile))
            File.Delete(_tempFile);
    }
}
