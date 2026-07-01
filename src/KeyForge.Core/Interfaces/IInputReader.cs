using KeyForge.Core.Models;

namespace KeyForge.Core.Interfaces;

/// <summary>
/// Reads raw HID reports from a physical input device (keyboard).
/// </summary>
public interface IInputReader : IAsyncDisposable
{
    /// <summary>
    /// Opens / connects to the underlying device.
    /// Must be called before <see cref="ReadReportAsync"/>.
    /// </summary>
    Task OpenAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously yields HID reports as the user types.
    /// The enumerable completes when the device is disconnected or cancellation is requested.
    /// </summary>
    IAsyncEnumerable<HidReport> ReadReportsAsync(CancellationToken cancellationToken = default);
}
