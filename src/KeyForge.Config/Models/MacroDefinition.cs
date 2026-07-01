namespace KeyForge.Config.Models;

/// <summary>
/// A macro: a sequence of keystroke steps emitted when a trigger key is pressed.
/// </summary>
public sealed class MacroDefinition
{
    /// <summary>The triggering key code in hex string form ("0x04").</summary>
    public string TriggerKey { get; set; } = string.Empty;

    /// <summary>Ordered list of steps to emit.</summary>
    public List<MacroStep> Steps { get; set; } = [];
}

/// <summary>One step within a macro — a key press with optional modifiers.</summary>
public sealed class MacroStep
{
    /// <summary>HID key code to send, hex string ("0x28" = Enter) or null for modifier-only step.</summary>
    public string? Key { get; set; }

    /// <summary>Modifier bitmask to hold during this step (hex string or integer).</summary>
    public string Modifiers { get; set; } = "0x00";

    /// <summary>
    /// If true, only send the press; if false (default) also send the release immediately after.
    /// Useful for building chord macros manually.
    /// </summary>
    public bool HoldOnly { get; set; } = false;

    /// <summary>Delay in milliseconds to wait after this step before sending the next.</summary>
    public int DelayMs { get; set; } = 0;
}
