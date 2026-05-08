using System.Diagnostics;

namespace SetProcPriorityAffinity.Config;

public class ProcessRule
{
    public string ProcessName { get; set; } = string.Empty;

    public ProcessPriorityClass PriorityClass { get; set; } = ProcessPriorityClass.Normal;

    public string AffinityMask { get; set; } = "0xFF";

    public bool Enabled { get; set; } = true;
}
