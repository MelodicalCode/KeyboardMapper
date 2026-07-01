using KeyForge.Core.Models;

namespace KeyForge.Core.Interfaces;

/// <summary>
/// Writes HID reports to the USB gadget output device (/dev/hidg0).
/// </summary>
public interface IGadgetWriter : IAsyncDisposable
{
    /// <summary>Opens the gadget device for writing.</summary>
    Task OpenAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes one or more HID reports to the gadget.
    /// For macros this may be called multiple times in sequence.
    /// </summary>
    Task WriteReportAsync(HidReport report, CancellationToken cancellationToken = default);
}
