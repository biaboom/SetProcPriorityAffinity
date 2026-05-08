using System.Globalization;

namespace SetProcPriorityAffinity.Config;

public static class AffinityMaskHelper
{
    public static long ParseHex(string hex)
    {
        ArgumentNullException.ThrowIfNull(hex);

        ReadOnlySpan<char> span = hex.AsSpan().Trim();
        if (span.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ||
            span.StartsWith("0X", StringComparison.OrdinalIgnoreCase))
        {
            span = span[2..];
        }

        if (span.IsEmpty)
            throw new FormatException("Affinity mask hex string is empty after trimming prefix.");

        return long.Parse(span, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }
}
