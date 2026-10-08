namespace Brezel.Scheduling;

/// <summary>
/// A classic 5 field cron expression: minute, hour, day of month, month, day of week.
/// </summary>
/// <remarks>
/// Supports <c>*</c>, lists, ranges, steps and english names (<c>jan</c>, <c>mon</c>). Sunday is 0 or 7.
/// When day of month and day of week are both restricted, a day matches if one of them matches,
/// like in vixie cron. <c>L</c>, <c>W</c> and <c>?</c> are not supported.
/// </remarks>
public class CronExpression
{
    private readonly CronField[] _fields; // min, hour, dom, month, dow
    private readonly bool _domRestricted;
    private readonly bool _dowRestricted;

    private CronExpression(CronField[] fields, bool domRestricted, bool dowRestricted)
    {
        _fields = fields;
        _domRestricted = domRestricted;
        _dowRestricted = dowRestricted;
    }

    /// <summary>Parses a 5 field expression, for example <c>*/15 8-18 * * mon-fri</c>.</summary>
    /// <exception cref="FormatException">Wrong number of fields, or a value out of range.</exception>
    public static CronExpression Parse(string expr)
    {
        var parts = expr.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 5)
            throw new FormatException($"expected 5 fields, got {parts.Length}: '{expr}'");
        bool domR = parts[2] != "*";
        bool dowR = parts[4] != "*";
        return new CronExpression(new[]
        {
            CronField.Parse(parts[0], 0, 59, null),
            CronField.Parse(parts[1], 0, 23, null),
            CronField.Parse(parts[2], 1, 31, null),
            CronField.Parse(parts[3], 1, 12, s_months),
            CronField.Parse(parts[4], 0, 7,  s_days),
        }, domR, dowR);
    }

    private static readonly Dictionary<string, int> s_months = new(StringComparer.OrdinalIgnoreCase)
    {
        ["jan"] = 1, ["feb"] = 2, ["mar"] = 3, ["apr"] = 4,
        ["may"] = 5, ["jun"] = 6, ["jul"] = 7, ["aug"] = 8,
        ["sep"] = 9, ["oct"] = 10, ["nov"] = 11, ["dec"] = 12,
    };

    private static readonly Dictionary<string, int> s_days = new(StringComparer.OrdinalIgnoreCase)
    {
        ["sun"] = 0, ["mon"] = 1, ["tue"] = 2, ["wed"] = 3,
        ["thu"] = 4, ["fri"] = 5, ["sat"] = 6,
    };

    private bool MatchDow(DateTime dt)
    {
        int dow = (int)dt.DayOfWeek;
        return _fields[4].Contains(dow) || (dow == 0 && _fields[4].Contains(7));
    }

    /// <summary>Returns true if the expression matches this minute. Seconds are ignored.</summary>
    public bool IsMatch(DateTime dt) =>
        _fields[0].Contains(dt.Minute)
        && _fields[1].Contains(dt.Hour)
        && _fields[3].Contains(dt.Month)
        && MatchDom(dt);

    private bool MatchDom(DateTime dt)
    {
        bool domOk = _fields[2].Contains(dt.Day);
        bool dowOk = MatchDow(dt);
        if (_domRestricted && _dowRestricted) return domOk || dowOk;
        return domOk && dowOk;
    }

    /// <summary>Returns the first matching minute strictly after <paramref name="from"/>.</summary>
    /// <remarks>
    /// Jumps over months, days and hours that can't match instead of testing every minute.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Nothing matches in the next 4 years, for example <c>0 0 31 2 *</c>.
    /// </exception>
    public DateTime GetNext(DateTime from)
    {
        var t = from.AddSeconds(-from.Second).AddMilliseconds(-from.Millisecond).AddMinutes(1);
        var limit = t.AddYears(4);

        while (t < limit)
        {
            // skip to the next valid month if needed
            if (!_fields[3].Contains(t.Month))
            {
                t = new DateTime(t.Month == 12 ? t.Year + 1 : t.Year,
                                 t.Month == 12 ? 1 : t.Month + 1, 1, 0, 0, 0);
                continue;
            }

            // skip days where neither dom nor dow match
            if (!MatchDom(t))
            {
                t = new DateTime(t.Year, t.Month, t.Day, 0, 0, 0).AddDays(1);
                continue;
            }

            // skip hours
            if (!_fields[1].Contains(t.Hour))
            {
                t = new DateTime(t.Year, t.Month, t.Day, t.Hour, 0, 0).AddHours(1);
                continue;
            }

            // scan minutes in this hour
            if (!_fields[0].Contains(t.Minute))
            {
                t = t.AddMinutes(1);
                continue;
            }

            return t;
        }

        throw new InvalidOperationException("no next occurrence within 4 years");
    }
}

// field parser: *, n, n-m, */step, n-m/step, liste, noms (jan/mon...)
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

    public static CronField Parse(string s, int min, int max, Dictionary<string, int>? names)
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
                from = ParseValue(range[..dash], min, max, names);
                to   = ParseValue(range[(dash + 1)..], min, max, names);
            }
            else
            {
                from = to = ParseValue(range, min, max, names);
            }

            for (int v = from; v <= to; v += step)
                bits[v - min] = true;
        }

        return new CronField(bits, min);
    }

    private static int ParseValue(string s, int min, int max, Dictionary<string, int>? names)
    {
        if (names != null && names.TryGetValue(s, out var named))
            return named;
        int n = int.Parse(s);
        if (n < min || n > max)
            throw new FormatException($"value {n} out of range [{min},{max}]");
        return n;
    }
}
