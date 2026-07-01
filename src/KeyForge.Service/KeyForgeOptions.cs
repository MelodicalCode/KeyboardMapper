namespace KeyForge.Service;

/// <summary>
/// Runtime options bound from <c>appsettings.json</c> under the "KeyForge" section.
/// </summary>
public sealed class KeyForgeOptions
{
    public const string Section = "KeyForge";

    /// <summary>Path to the Linux HID input device (e.g. /dev/hidraw0).</summary>
    public string InputDevicePath { get; set; } = "/dev/hidraw0";

    /// <summary>Path to the Linux USB gadget output device.</summary>
    public string GadgetDevicePath { get; set; } = "/dev/hidg0";

    /// <summary>Path to the JSON keymap configuration file.</summary>
    public string KeymapPath { get; set; } = "/etc/keyforge/keymap.json";
}
