using System.Diagnostics;
using SetProcPriorityAffinity.Config;

namespace SetProcPriorityAffinity.Services;

public class ProcessPriorityApplier
{
    private readonly ILogger<ProcessPriorityApplier> _logger;

    public ProcessPriorityApplier(ILogger<ProcessPriorityApplier> logger)
    {
        _logger = logger;
    }

    public async Task<bool> ApplyAsync(int pid, ProcessRule rule, CancellationToken ct = default)
    {
        try
        {
            Process? process = null;
            for (int retry = 0; retry < 3; retry++)
            {
                try
                {
                    process = Process.GetProcessById(pid);
                    break;
                }
                catch (ArgumentException) when (retry < 2)
                {
                    await Task.Delay(100 * (retry + 1), ct);
                }
            }

            if (process == null)
            {
                _logger.LogWarning("Process {Pid} not found after retries (may have exited before applying rules).", pid);
                return false;
            }

            using (process)
            {
                bool changed = false;

                // Apply priority
                if (process.PriorityClass != rule.PriorityClass)
                {
                    process.PriorityClass = rule.PriorityClass;
                    _logger.LogInformation(
                        "Process {Pid} ({Name}) priority set to {Priority}",
                        pid, process.ProcessName, rule.PriorityClass);
                    changed = true;
                }

                // Apply CPU affinity
                if (!string.IsNullOrWhiteSpace(rule.AffinityMask))
                {
                    long mask = AffinityMaskHelper.ParseHex(rule.AffinityMask);
                    if (OperatingSystem.IsWindows())
                    {
                        IntPtr maskPtr = new IntPtr(mask);
                        if (process.ProcessorAffinity != maskPtr)
                        {
                            process.ProcessorAffinity = maskPtr;
                            _logger.LogInformation(
                                "Process {Pid} ({Name}) affinity mask set to 0x{Mask:X}",
                                pid, process.ProcessName, mask);
                            changed = true;
                        }
                    }
                }

                return changed;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex,
                "Error applying rule to process {Pid}. Rule: {RuleName}",
                pid, rule.ProcessName);
            return false;
        }
    }
}
