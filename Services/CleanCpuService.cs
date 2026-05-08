using System.Diagnostics;
using SetProcPriorityAffinity.Config;
using Microsoft.Extensions.Options;

namespace SetProcPriorityAffinity.Services;

public sealed class CleanCpuService : BackgroundService
{
    private readonly ProcessWatcher _watcher;
    private readonly ProcessRuleMatcher _matcher;
    private readonly ProcessPriorityApplier _applier;
    private readonly IOptionsMonitor<CleanCpuConfig> _configMonitor;
    private readonly ILogger<CleanCpuService> _logger;
    private readonly IHostEnvironment _env;

    public CleanCpuService(
        ProcessWatcher watcher,
        ProcessRuleMatcher matcher,
        ProcessPriorityApplier applier,
        IOptionsMonitor<CleanCpuConfig> configMonitor,
        ILogger<CleanCpuService> logger,
        IHostEnvironment env)
    {
        _watcher = watcher;
        _matcher = matcher;
        _applier = applier;
        _configMonitor = configMonitor;
        _logger = logger;
        _env = env;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("SetProcPriorityAffinity service starting. Environment: {Env}", _env.EnvironmentName);

        ValidateCurrentConfig();

        if (_configMonitor.CurrentValue.EnableStartupSweep)
        {
            await RunStartupSweepAsync(stoppingToken);
        }

        _watcher.Start();

        // React to config hot-reload
        using var changeListener = _configMonitor.OnChange((config, _) =>
        {
            _logger.LogInformation("Configuration reloaded.");
            ValidateCurrentConfig();
        });

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Expected shutdown
        }

        _logger.LogInformation("SetProcPriorityAffinity service stopping...");
        _watcher.Stop();
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _watcher.Stop();
        return base.StopAsync(cancellationToken);
    }

    private void ValidateCurrentConfig()
    {
        var errors = _configMonitor.CurrentValue.Validate();
        foreach (var error in errors)
        {
            _logger.LogWarning("Configuration validation: {Error}", error);
        }
    }

    private async Task RunStartupSweepAsync(CancellationToken ct)
    {
        _logger.LogInformation("Running startup sweep for existing processes...");
        try
        {
            var processes = Process.GetProcesses();
            var rules = _configMonitor.CurrentValue.Rules;

            int matched = 0;
            foreach (var process in processes)
            {
                if (ct.IsCancellationRequested) break;
                try
                {
                    var rule = _matcher.Match(rules, process.ProcessName);
                    if (rule != null)
                    {
                        matched++;
                        await _applier.ApplyAsync(process.Id, rule, ct);
                    }
                }
                catch (InvalidOperationException)
                {
                    // Process exited during iteration — skip
                }
                finally
                {
                    process.Dispose();
                }
            }
            _logger.LogInformation("Startup sweep complete. Matched and processed {Count} process(es).", matched);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error during startup sweep (non-fatal).");
        }
    }
}
