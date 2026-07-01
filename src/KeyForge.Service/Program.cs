using KeyForge.Config;
using KeyForge.Core.Interfaces;
using KeyForge.Linux;
using KeyForge.Mapping;
using KeyForge.Service;
using Microsoft.Extensions.Options;


var builder = Host.CreateApplicationBuilder(args);

// ── Configuration ────────────────────────────────────────────────────────────
builder.Services.Configure<KeyForgeOptions>(
    builder.Configuration.GetSection(KeyForgeOptions.Section));

// ── KeyForge Services ────────────────────────────────────────────────────────
builder.Services.AddSingleton<ConfigLoader>(sp =>
{
    var opts   = sp.GetRequiredService<IOptions<KeyForgeOptions>>().Value;
    var loader = new ConfigLoader(opts.KeymapPath);
    loader.Load(watchForChanges: true);
    return loader;
});

builder.Services.AddSingleton<IKeyMapper>(sp =>
{
    var configLoader = sp.GetRequiredService<ConfigLoader>();
    return new MappingPipeline(configLoader);
});

builder.Services.AddSingleton<IInputReader>(sp =>
{
    var opts = sp.GetRequiredService<IOptions<KeyForgeOptions>>().Value;
    return new EvdevInputReader(opts.InputDevicePath);
});

builder.Services.AddSingleton<IGadgetWriter>(sp =>
{
    var opts = sp.GetRequiredService<IOptions<KeyForgeOptions>>().Value;
    return new HidGadgetWriter(opts.GadgetDevicePath);
});

builder.Services.AddHostedService<KeyForgeWorker>();

// ── Systemd integration ──────────────────────────────────────────────────────
builder.Services.AddSystemd();

var host = builder.Build();
host.Run();
