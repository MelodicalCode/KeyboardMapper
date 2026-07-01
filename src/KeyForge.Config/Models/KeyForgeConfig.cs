namespace KeyForge.Config.Models;

/// <summary>
/// Root configuration object, deserialized from keymap.json.
/// </summary>
public sealed class KeyForgeConfig
{
    /// <summary>Simple key-to-key remaps. Keys are HID usage codes in hex string form ("0x39").</summary>
    public Dictionary<string, string> Remaps { get; set; } = [];

    /// <summary>Named macros triggered by a single key press.</summary>
    public Dictionary<string, MacroDefinition> Macros { get; set; } = [];

    /// <summary>Optional human-readable profile name shown in logs.</summary>
    public string ProfileName { get; set; } = "Default";
}
