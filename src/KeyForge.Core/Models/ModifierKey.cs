namespace KeyForge.Core.Models;

/// <summary>
/// Modifier key bitmask — byte 0 of an 8-byte HID boot keyboard report.
/// </summary>
[Flags]
public enum ModifierKey : byte
{
    None       = 0x00,
    LeftCtrl   = 0x01,
    LeftShift  = 0x02,
    LeftAlt    = 0x04,
    LeftGui    = 0x08,  // Windows / Cmd / Super
    RightCtrl  = 0x10,
    RightShift = 0x20,
    RightAlt   = 0x40,
    RightGui   = 0x80,
}
