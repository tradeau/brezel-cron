namespace Brezel.Scheduling;

/// <summary>Short durations as used in the config file: <c>30s</c>, <c>15m</c>, <c>2h</c>, <c>1h30m</c>.</summary>
public static class Duration
{
    /// <summary>Parses one or more number + unit pairs. Units are <c>s</c>, <c>m</c> and <c>h</c>.</summary>
    /// <exception cref="FormatException">Empty string, missing unit or unknown unit.</exception>
    public static TimeSpan Parse(string s)
    {
        s = s.Trim();
        if (string.IsNullOrEmpty(s))
            throw new FormatException("empty duration");

        var total = TimeSpan.Zero;
        int i = 0;
        while (i < s.Length)
        {
            int start = i;
            while (i < s.Length && char.IsDigit(s[i])) i++;
            if (i == start) throw new FormatException($"expected number at position {i} in '{s}'");
            int n = int.Parse(s[start..i]);

            if (i >= s.Length) throw new FormatException($"missing unit after {n} in '{s}'");
            char unit = s[i++];
            total += unit switch
            {
                's' => TimeSpan.FromSeconds(n),
                'm' => TimeSpan.FromMinutes(n),
                'h' => TimeSpan.FromHours(n),
                _   => throw new FormatException($"unknown unit '{unit}' in '{s}'"),
            };
        }
        return total;
    }
}
