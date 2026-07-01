using KeyForge.Config;
using KeyForge.Config.Models;
using KeyForge.Core.Interfaces;
using KeyForge.Core.Models;

namespace KeyForge.Mapping;

/// <summary>
/// Applies key remaps from the active <see cref="KeyForgeConfig"/>.
/// Key codes listed in <c>Remaps</c> are substituted before macro expansion.
/// </summary>
public sealed class KeyMapper : IKeyMapper
{
    private readonly ConfigLoader _configLoader;
    private Dictionary<KeyCode, KeyCode> _remapTable = [];

    public KeyMapper(ConfigLoader configLoader)
    {
        _configLoader = configLoader ?? throw new ArgumentNullException(nameof(configLoader));
        _configLoader.ConfigReloaded += (_, cfg) => RebuildRemapTable(cfg);
        RebuildRemapTable(_configLoader.Current);
    }

    public IReadOnlyList<HidReport> Process(HidReport incoming)
    {
        var output = incoming.Clone();

        for (int i = 0; i < 6; i++)
        {
            if (output.Keys[i] != KeyCode.None && _remapTable.TryGetValue(output.Keys[i], out var mapped))
                output.Keys[i] = mapped;
        }

        return [output];
    }

    public void ReloadConfig() => RebuildRemapTable(_configLoader.Current);

    private void RebuildRemapTable(KeyForgeConfig config)
    {
        var table = new Dictionary<KeyCode, KeyCode>(config.Remaps.Count);

        foreach (var (fromStr, toStr) in config.Remaps)
        {
            if (TryParseKeyCode(fromStr, out var from) && TryParseKeyCode(toStr, out var to))
                table[from] = to;
            else
                Console.Error.WriteLine($"[KeyMapper] Skipping invalid remap: '{fromStr}' -> '{toStr}'");
        }

        _remapTable = table;
    }

    private static bool TryParseKeyCode(string value, out KeyCode code)
    {
        code = KeyCode.None;
        if (string.IsNullOrWhiteSpace(value)) return false;

        // Accept hex ("0x39", "39") or named enum values ("CapsLock")
        if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            if (byte.TryParse(value[2..], System.Globalization.NumberStyles.HexNumber, null, out var b))
            {
                code = (KeyCode)b;
                return true;
            }
            return false;
        }

        return Enum.TryParse(value, ignoreCase: true, out code);
    }
}
