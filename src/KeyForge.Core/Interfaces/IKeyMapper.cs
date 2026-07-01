using KeyForge.Core.Models;

namespace KeyForge.Core.Interfaces;

/// <summary>
/// Transforms an incoming <see cref="HidReport"/> into one or more outgoing reports
/// by applying remaps and expanding macros.
/// </summary>
public interface IKeyMapper
{
    /// <summary>
    /// Process one incoming report.
    /// Returns an ordered sequence of reports that should be forwarded to the gadget.
    /// For simple remaps this is a single report; for macros it may be several.
    /// </summary>
    IReadOnlyList<HidReport> Process(HidReport incoming);

    /// <summary>Reload the active mapping configuration at runtime.</summary>
    void ReloadConfig();
}
