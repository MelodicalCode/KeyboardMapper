using KeyForge.Config;
using KeyForge.Config.Models;
using KeyForge.Core.Models;

namespace KeyForge.Mapping;

/// <summary>
/// Expands macro trigger keys into ordered sequences of <see cref="HidReport"/> steps.
/// </summary>
public sealed class MacroEngine
{
    private readonly ConfigLoader _configLoader;
    private Dictionary<KeyCode, MacroDefinition> _macroTable = [];

    public MacroEngine(ConfigLoader configLoader)
    {
        _configLoader = configLoader ?? throw new ArgumentNullException(nameof(configLoader));
        _configLoader.ConfigReloaded += (_, cfg) => RebuildMacroTable(cfg);
        RebuildMacroTable(_configLoader.Current);
    }

    /// <summary>
    /// Returns true if <paramref name="key"/> triggers a macro and populates
    /// <paramref name="reports"/> with the ordered reports to emit.
    /// </summary>
    public bool TryExpand(KeyCode key, out IReadOnlyList<HidReport> reports)
    {
        if (!_macroTable.TryGetValue(key, out var macro))
        {
            reports = [];
            return false;
        }

        var result = new List<HidReport>();

        foreach (var step in macro.Steps)
        {
            var pressReport = BuildStepReport(step);
            result.Add(pressReport);

            if (!step.HoldOnly)
                result.Add(HidReport.Empty); // key release
        }

        reports = result;
        return true;
    }

    private static HidReport BuildStepReport(MacroStep step)
    {
        var report = new HidReport
        {
            Modifiers = ParseModifiers(step.Modifiers),
        };

        if (!string.IsNullOrWhiteSpace(step.Key) && TryParseKeyCode(step.Key, out var code))
            report.Keys[0] = code;

        return report;
    }

    private static ModifierKey ParseModifiers(string value)
    {
        if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase) &&
            byte.TryParse(value[2..], System.Globalization.NumberStyles.HexNumber, null, out var b))
            return (ModifierKey)b;

        return Enum.TryParse<ModifierKey>(value, ignoreCase: true, out var mod) ? mod : ModifierKey.None;
    }

    private static bool TryParseKeyCode(string value, out KeyCode code)
    {
        code = KeyCode.None;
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

    private void RebuildMacroTable(KeyForgeConfig config)
    {
        var table = new Dictionary<KeyCode, MacroDefinition>(config.Macros.Count);

        foreach (var (_, macro) in config.Macros)
        {
            if (TryParseKeyCode(macro.TriggerKey, out var triggerCode))
                table[triggerCode] = macro;
            else
                Console.Error.WriteLine($"[MacroEngine] Skipping macro with invalid trigger: '{macro.TriggerKey}'");
        }

        _macroTable = table;
    }
}
