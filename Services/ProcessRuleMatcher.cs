using SetProcPriorityAffinity.Config;

namespace SetProcPriorityAffinity.Services;

public class ProcessRuleMatcher
{
    public ProcessRule? Match(IReadOnlyList<ProcessRule> rules, string processName)
    {
        string normalized = StripExtension(processName);
        foreach (var rule in rules)
        {
            if (!rule.Enabled) continue;
            string ruleNormalized = StripExtension(rule.ProcessName);
            if (string.Equals(normalized, ruleNormalized, StringComparison.OrdinalIgnoreCase))
            {
                return rule;
            }
        }
        return null;
    }

    private static string StripExtension(string name)
    {
        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            return name[..^4];
        return name;
    }
}
