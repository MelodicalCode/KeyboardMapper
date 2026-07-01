using System.Text.Json;
using KeyForge.Config;
using KeyForge.Config.Models;
using KeyForge.Core.Models;
using KeyForge.Mapping;

namespace KeyForge.Tests;

public class MacroEngineTests : IDisposable
{
    private readonly string _tempFile;
    private ConfigLoader? _loader;

    public MacroEngineTests()
    {
        _tempFile = Path.GetTempFileName();
    }

    [Fact]
    public void TryExpand_ReturnsFalseForUnmappedKey()
    {
        WriteConfig(new KeyForgeConfig());
        CreateLoader();
        var engine = new MacroEngine(_loader!);

        Assert.False(engine.TryExpand(KeyCode.A, out _));
    }

    [Fact]
    public void TryExpand_ExpandsMacroIntoReports()
    {
        WriteConfig(new KeyForgeConfig
        {
            Macros = new()
            {
                ["Hello"] = new MacroDefinition
                {
                    TriggerKey = "F11",
                    Steps =
                    [
                        new MacroStep { Key = "H", Modifiers = "0x02" },
                        new MacroStep { Key = "I", Modifiers = "0x00" },
                    ],
                },
            },
        });
        CreateLoader();
        var engine = new MacroEngine(_loader!);

        Assert.True(engine.TryExpand(KeyCode.F11, out var reports));

        // Each step produces a press + a release = 4 reports total
        Assert.Equal(4, reports.Count);

        // First report: Shift (0x02) + H
        Assert.Equal((ModifierKey)0x02, reports[0].Modifiers);
        Assert.Equal(KeyCode.H, reports[0].Keys[0]);

        // Second report: key release (all zeros)
        Assert.Equal(ModifierKey.None, reports[1].Modifiers);
        Assert.Equal(KeyCode.None, reports[1].Keys[0]);
    }

    [Fact]
    public void TryExpand_HoldOnly_OmitsRelease()
    {
        WriteConfig(new KeyForgeConfig
        {
            Macros = new()
            {
                ["HoldTest"] = new MacroDefinition
                {
                    TriggerKey = "F10",
                    Steps = [new MacroStep { Key = "A", HoldOnly = true }],
                },
            },
        });
        CreateLoader();
        var engine = new MacroEngine(_loader!);

        Assert.True(engine.TryExpand(KeyCode.F10, out var reports));
        Assert.Single(reports); // no release report
    }

    private void WriteConfig(KeyForgeConfig config)
    {
        var json = JsonSerializer.Serialize(config);
        File.WriteAllText(_tempFile, json);
    }

    private void CreateLoader()
    {
        _loader?.Dispose();
        _loader = new ConfigLoader(_tempFile);
        _loader.Load(watchForChanges: false);
    }

    public void Dispose()
    {
        _loader?.Dispose();
        if (File.Exists(_tempFile))
            File.Delete(_tempFile);
    }
}
