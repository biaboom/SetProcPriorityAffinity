using System.Management;
using SetProcPriorityAffinity.Config;
using Microsoft.Extensions.Options;

namespace SetProcPriorityAffinity.Services;

public sealed class ProcessWatcher : IDisposable
{
    private ManagementEventWatcher? _watcher;
    private readonly ProcessRuleMatcher _matcher;
    private readonly ProcessPriorityApplier _applier;
    private readonly IOptionsMonitor<CleanCpuConfig> _configMonitor;
    private readonly ILogger<ProcessWatcher> _logger;
    private readonly object _lock = new();

    public ProcessWatcher(
        ProcessRuleMatcher matcher,
        ProcessPriorityApplier applier,
        IOptionsMonitor<CleanCpuConfig> configMonitor,
        ILogger<ProcessWatcher> logger)
    {
        _matcher = matcher;
        _applier = applier;
        _configMonitor = configMonitor;
        _logger = logger;
    }

    public void Start()
    {
        lock (_lock)
        {
            if (_watcher != null) return;

            try
            {
                var query = new WqlEventQuery("SELECT * FROM Win32_ProcessStartTrace");
                _watcher = new ManagementEventWatcher(query);
                _watcher.EventArrived += OnEventArrived;
                _watcher.Start();
                _logger.LogInformation("WMI process watcher started.");
            }
            catch (ManagementException ex) when (ex.ErrorCode == ManagementStatus.AccessDenied)
            {
                _logger.LogError("WMI access denied. Win32_ProcessStartTrace requires administrative privileges. When running as a Windows service (LocalSystem) this will work correctly.");
                _watcher = null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start WMI event watcher.");
                _watcher = null;
            }
        }
    }

    public void Stop()
    {
        lock (_lock)
        {
            if (_watcher == null) return;

            try { _watcher.Stop(); }
            catch (Exception ex) { _logger.LogWarning(ex, "Error stopping WMI watcher (non-fatal)."); }

            _watcher.EventArrived -= OnEventArrived;
            _watcher.Dispose();
            _watcher = null;
            _logger.LogInformation("WMI process watcher stopped.");
        }
    }

    public void Dispose() => Stop();

    private void OnEventArrived(object sender, EventArrivedEventArgs e)
    {
        try
        {
            var processName = (string)e.NewEvent.Properties["ProcessName"].Value;
            var processId = (uint)e.NewEvent.Properties["ProcessID"].Value;

            _logger.LogTrace("New process detected: {Name} (PID: {Pid})", processName, processId);

            var rules = _configMonitor.CurrentValue.Rules;
            var rule = _matcher.Match(rules, processName);

            if (rule != null)
            {
                _logger.LogDebug(
                    "Rule matched: {Name} -> Priority={Priority}, Affinity=0x{Mask}",
                    processName, rule.PriorityClass, rule.AffinityMask);

                // Fire-and-forget: if the process exits during retries, the applier handles it.
                _ = _applier.ApplyAsync((int)processId, rule);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled error processing WMI process start event.");
        }
    }
}
