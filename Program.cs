using System.Diagnostics;
using SetProcPriorityAffinity.Config;
using SetProcPriorityAffinity.Services;
using Microsoft.Extensions.Configuration;

var builder = Host.CreateApplicationBuilder(args);

// Configuration
builder.Configuration.AddJsonFile(
    "cleancpu.config.json",
    optional: true,
    reloadOnChange: true);

// Bind the entire root of cleancpu.config.json to CleanCpuConfig
builder.Services.Configure<CleanCpuConfig>(builder.Configuration);

// Windows Service integration
builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "SetProcPriorityAffinity";
});

// Logging
builder.Logging.AddEventLog(settings =>
{
    settings.SourceName = "SetProcPriorityAffinity";
});

if (builder.Environment.IsDevelopment())
{
    builder.Logging.AddConsole();
    builder.Logging.AddDebug();
}

// DI registrations
builder.Services.AddSingleton<ProcessRuleMatcher>();
builder.Services.AddSingleton<ProcessPriorityApplier>();
builder.Services.AddSingleton<ProcessWatcher>();
builder.Services.AddHostedService<CleanCpuService>();

// Build host
var host = builder.Build();

// Ensure event log source exists (best-effort, requires admin)
try
{
    if (!EventLog.SourceExists("SetProcPriorityAffinity"))
    {
        EventLog.CreateEventSource("SetProcPriorityAffinity", "Application");
    }
}
catch
{
    // Non-fatal — logging will degrade gracefully
}

await host.RunAsync();
