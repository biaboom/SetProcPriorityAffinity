using System.Diagnostics;

namespace SetProcPriorityAffinity.Config;

public class CleanCpuConfig
{
    public List<ProcessRule> Rules { get; set; } = new();

    public bool EnableStartupSweep { get; set; } = true;

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        for (int i = 0; i < Rules.Count; i++)
        {
            var rule = Rules[i];
            if (string.IsNullOrWhiteSpace(rule.ProcessName))
                errors.Add($"Rule #{i}: ProcessName is empty.");

            if (rule.PriorityClass is not (ProcessPriorityClass.Idle
                or ProcessPriorityClass.Normal
                or ProcessPriorityClass.High
                or ProcessPriorityClass.RealTime
                or ProcessPriorityClass.BelowNormal
                or ProcessPriorityClass.AboveNormal))
            {
                errors.Add($"Rule #{i}: PriorityClass \"{rule.PriorityClass}\" is not a valid value.");
            }

            if (!string.IsNullOrWhiteSpace(rule.AffinityMask))
            {
                try
                {
                    long parsed = AffinityMaskHelper.ParseHex(rule.AffinityMask);
                    if (parsed == 0)
                        errors.Add($"Rule #{i}: AffinityMask \"{rule.AffinityMask}\" resolves to zero, which is invalid.");
                }
                catch (Exception ex)
                {
                    errors.Add($"Rule #{i}: Cannot parse AffinityMask \"{rule.AffinityMask}\": {ex.Message}");
                }
            }
        }
        return errors;
    }
}
