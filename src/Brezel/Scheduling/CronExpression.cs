namespace Brezel.Scheduling;

public class CronExpression
{
    private readonly CronField[] _fields; // min, hour, dom, month, dow

    private CronExpression(CronField[] fields) => _fields = fields;

    public static CronExpression Parse(string expr)
    {
        var parts = expr.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 5)
            throw new FormatException($"expected 5 fields, got {parts.Length}: '{expr}'");
        return new CronExpression(new[]
        {
            CronField.Parse(parts[0], 0, 59),
            CronField.Parse(parts[1], 0, 23),
            CronField.Parse(parts[2], 1, 31),
            CronField.Parse(parts[3], 1, 12),
            CronField.Parse(parts[4], 0, 7),   // 0-6, 7 = dimanche aussi (comme vixie)
        });
    }

    private bool MatchDow(DateTime dt)
    {
        int dow = (int)dt.DayOfWeek; // DayOfWeek.Sunday = 0
        // accept both 0 and 7 for sunday
        return _fields[4].Contains(dow) || (dow == 0 && _fields[4].Contains(7));
    }

    public bool IsMatch(DateTime dt) =>
        _fields[0].Contains(dt.Minute)
        && _fields[1].Contains(dt.Hour)
        && _fields[2].Contains(dt.Day)
        && _fields[3].Contains(dt.Month)
        && MatchDow(dt);
}

// field parser: *, n, n-m, */step, n-m/step, liste
internal class CronField
{
    private readonly bool[] _bits;
    private readonly int _min;

    private CronField(bool[] bits, int min)
    {
        _bits = bits;
        _min = min;
    }

    public bool Contains(int v)
    {
        int idx = v - _min;
        return idx >= 0 && idx < _bits.Length && _bits[idx];
    }

    public static CronField Parse(string s, int min, int max)
    {
        var bits = new bool[max - min + 1];

        foreach (var part in s.Split(','))
        {
            string range = part;
            int step = 1;

            int slashIdx = part.IndexOf('/');
            if (slashIdx >= 0)
            {
                range = part[..slashIdx];
                step = int.Parse(part[(slashIdx + 1)..]);
            }

            int from, to;
            if (range == "*")
            {
                from = min; to = max;
            }
            else if (range.Contains('-'))
            {
                var dash = range.IndexOf('-');
                from = ParseValue(range[..dash], min, max);
                to   = ParseValue(range[(dash + 1)..], min, max);
            }
            else
            {
                from = to = ParseValue(range, min, max);
            }

            for (int v = from; v <= to; v += step)
                bits[v - min] = true;
        }

        return new CronField(bits, min);
    }

    private static int ParseValue(string s, int min, int max)
    {
        int n = int.Parse(s);
        if (n < min || n > max)
            throw new FormatException($"value {n} out of range [{min},{max}]");
        return n;
    }
}
