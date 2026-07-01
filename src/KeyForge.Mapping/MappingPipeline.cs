using KeyForge.Config;
using KeyForge.Core.Interfaces;
using KeyForge.Core.Models;

namespace KeyForge.Mapping;

/// <summary>
/// Composes <see cref="KeyMapper"/> and <see cref="MacroEngine"/> into a single
/// <see cref="IKeyMapper"/> pipeline:
///   1. Apply key remaps.
///   2. Check if any resulting key triggers a macro; if so, expand it.
/// </summary>
public sealed class MappingPipeline : IKeyMapper
{
    private readonly KeyMapper _keyMapper;
    private readonly MacroEngine _macroEngine;

    public MappingPipeline(ConfigLoader configLoader)
    {
        _keyMapper   = new KeyMapper(configLoader);
        _macroEngine = new MacroEngine(configLoader);
    }

    public IReadOnlyList<HidReport> Process(HidReport incoming)
    {
        var remapped = _keyMapper.Process(incoming);

        // Check first active key of the remapped report for macro trigger
        var firstKey = remapped[0].Keys[0];
        if (firstKey != KeyCode.None && _macroEngine.TryExpand(firstKey, out var macroReports))
            return macroReports;

        return remapped;
    }

    public void ReloadConfig()
    {
        _keyMapper.ReloadConfig();
    }
}
