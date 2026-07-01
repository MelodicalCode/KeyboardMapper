using System.Runtime.CompilerServices;
using KeyForge.Core.Interfaces;
using KeyForge.Core.Models;

namespace KeyForge.Linux;

/// <summary>
/// Reads raw 8-byte HID keyboard reports from a Linux evdev/HID character device
/// (e.g. <c>/dev/input/by-id/usb-...-event-kbd</c> or directly <c>/dev/hidraw0</c>).
///
/// The device must expose raw HID boot-protocol keyboard reports (8 bytes each).
/// Run the service as root or add the user to the <c>input</c> group.
/// </summary>
public sealed class EvdevInputReader : IInputReader
{
    private readonly string _devicePath;
    private FileStream? _stream;

    public EvdevInputReader(string devicePath)
    {
        if (string.IsNullOrWhiteSpace(devicePath))
            throw new ArgumentException("Device path must not be empty.", nameof(devicePath));
        _devicePath = devicePath;
    }

    public Task OpenAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_devicePath))
            throw new FileNotFoundException($"Input device not found: {_devicePath}");

        _stream = new FileStream(
            _devicePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite,
            bufferSize: HidReport.ReportSize,
            useAsync: true);

        return Task.CompletedTask;
    }

    public async IAsyncEnumerable<HidReport> ReadReportsAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (_stream is null)
            throw new InvalidOperationException("Call OpenAsync before reading.");

        var buffer = new byte[HidReport.ReportSize];

        while (!cancellationToken.IsCancellationRequested)
        {
            int bytesRead = 0;
            try
            {
                bytesRead = await _stream.ReadAsync(buffer, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                yield break;
            }
            catch (IOException ex)
            {
                Console.Error.WriteLine($"[EvdevInputReader] Device read error: {ex.Message}");
                yield break;
            }

            if (bytesRead == 0)
                yield break; // EOF / device removed

            if (bytesRead == HidReport.ReportSize)
                yield return HidReport.FromBytes(buffer);
        }
    }

    public ValueTask DisposeAsync()
    {
        if (_stream is not null)
            return _stream.DisposeAsync();
        return ValueTask.CompletedTask;
    }
}
