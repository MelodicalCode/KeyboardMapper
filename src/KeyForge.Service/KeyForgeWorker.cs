using KeyForge.Core.Interfaces;
using KeyForge.Core.Models;

namespace KeyForge.Service;

/// <summary>
/// Main background worker: reads from the input keyboard, runs reports through
/// the mapping pipeline, and forwards them to the HID gadget output.
/// </summary>
public sealed class KeyForgeWorker : BackgroundService
{
    private readonly IInputReader _inputReader;
    private readonly IGadgetWriter _gadgetWriter;
    private readonly IKeyMapper _keyMapper;
    private readonly ILogger<KeyForgeWorker> _logger;

    public KeyForgeWorker(
        IInputReader inputReader,
        IGadgetWriter gadgetWriter,
        IKeyMapper keyMapper,
        ILogger<KeyForgeWorker> logger)
    {
        _inputReader  = inputReader;
        _gadgetWriter = gadgetWriter;
        _keyMapper    = keyMapper;
        _logger       = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("KeyForge worker starting…");

        try
        {
            await _inputReader.OpenAsync(stoppingToken);
            await _gadgetWriter.OpenAsync(stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Failed to open devices. Ensure gadget and input paths are correct.");
            return;
        }

        _logger.LogInformation("Devices open. Forwarding keystrokes.");

        await foreach (var report in _inputReader.ReadReportsAsync(stoppingToken))
        {
            try
            {
                var outputs = _keyMapper.Process(report);

                foreach (var outReport in outputs)
                    await _gadgetWriter.WriteReportAsync(outReport, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing report: {Report}", report);
            }
        }

        // Send an all-keys-released report before shutting down
        try
        {
            await _gadgetWriter.WriteReportAsync(HidReport.Empty, stoppingToken);
        }
        catch { /* best-effort */ }

        _logger.LogInformation("KeyForge worker stopped.");
    }

    public override void Dispose()
    {
        _inputReader.DisposeAsync().AsTask().GetAwaiter().GetResult();
        _gadgetWriter.DisposeAsync().AsTask().GetAwaiter().GetResult();
        base.Dispose();
    }
}
