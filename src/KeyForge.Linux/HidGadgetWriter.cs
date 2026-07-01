using KeyForge.Core.Interfaces;
using KeyForge.Core.Models;

namespace KeyForge.Linux;

/// <summary>
/// Writes 8-byte HID keyboard reports to the Linux USB HID gadget character
/// device at <c>/dev/hidg0</c> (created by the <c>g_hid</c> / configfs gadget).
///
/// Requires the <c>dwc2</c> overlay and <c>libcomposite</c> module to be loaded
/// and the gadget configured as a keyboard HID device.
/// </summary>
public sealed class HidGadgetWriter : IGadgetWriter
{
    private readonly string _devicePath;
    private FileStream? _stream;

    public HidGadgetWriter(string devicePath = "/dev/hidg0")
    {
        if (string.IsNullOrWhiteSpace(devicePath))
            throw new ArgumentException("Device path must not be empty.", nameof(devicePath));
        _devicePath = devicePath;
    }

    public Task OpenAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_devicePath))
            throw new FileNotFoundException(
                $"HID gadget device not found: {_devicePath}. " +
                "Ensure dwc2 overlay is active and the gadget is configured.");

        _stream = new FileStream(
            _devicePath,
            FileMode.Open,
            FileAccess.Write,
            FileShare.None,
            bufferSize: HidReport.ReportSize,
            useAsync: true);

        return Task.CompletedTask;
    }

    public async Task WriteReportAsync(HidReport report, CancellationToken cancellationToken = default)
    {
        if (_stream is null)
            throw new InvalidOperationException("Call OpenAsync before writing.");

        var buffer = new byte[HidReport.ReportSize];
        report.ToBytes(buffer);
        await _stream.WriteAsync(buffer, cancellationToken);
        await _stream.FlushAsync(cancellationToken);
    }

    public ValueTask DisposeAsync()
    {
        if (_stream is not null)
            return _stream.DisposeAsync();
        return ValueTask.CompletedTask;
    }
}
