namespace KeyForge.Core.Models;

/// <summary>
/// A standard USB HID boot keyboard report (8 bytes).
///
/// Layout:
///   [0] Modifier bitmask
///   [1] Reserved (always 0x00)
///   [2..7] Up to 6 simultaneous key codes (0x00 = empty)
/// </summary>
public sealed class HidReport
{
    public const int ReportSize = 8;

    public ModifierKey Modifiers { get; set; }

    /// <summary>Up to 6 simultaneously held key codes.</summary>
    public KeyCode[] Keys { get; } = new KeyCode[6];

    /// <summary>Create an empty (all-zero) report representing no keys pressed.</summary>
    public static HidReport Empty => new();

    /// <summary>Parse a raw 8-byte buffer into a <see cref="HidReport"/>.</summary>
    public static HidReport FromBytes(ReadOnlySpan<byte> data)
    {
        if (data.Length < ReportSize)
            throw new ArgumentException($"HID report must be {ReportSize} bytes.", nameof(data));

        var report = new HidReport
        {
            Modifiers = (ModifierKey)data[0],
        };

        for (int i = 0; i < 6; i++)
            report.Keys[i] = (KeyCode)data[2 + i];

        return report;
    }

    /// <summary>Serialize back to an 8-byte buffer.</summary>
    public void ToBytes(Span<byte> destination)
    {
        if (destination.Length < ReportSize)
            throw new ArgumentException($"Destination must be at least {ReportSize} bytes.", nameof(destination));

        destination[0] = (byte)Modifiers;
        destination[1] = 0x00; // reserved
        for (int i = 0; i < 6; i++)
            destination[2 + i] = (byte)Keys[i];
    }

    /// <summary>Deep-copy this report.</summary>
    public HidReport Clone()
    {
        var copy = new HidReport { Modifiers = Modifiers };
        Array.Copy(Keys, copy.Keys, 6);
        return copy;
    }

    public override string ToString() =>
        $"Mod=0x{(byte)Modifiers:X2} Keys=[{string.Join(", ", Keys)}]";
}
