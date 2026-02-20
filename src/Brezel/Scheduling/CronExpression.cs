namespace Brezel.Scheduling;

// parser de base - seulement * et entiers pour l'instant
public class CronExpression
{
    private readonly string[] _fields;

    private CronExpression(string[] fields) => _fields = fields;

    public static CronExpression Parse(string expr)
    {
        var parts = expr.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 5)
            throw new FormatException($"expected 5 fields, got {parts.Length}: '{expr}'");
        return new CronExpression(parts);
    }

    private static bool MatchField(string f, int v)
    {
        if (f == "*") return true;
        return int.TryParse(f, out var n) && n == v;
    }

    public bool IsMatch(DateTime dt) =>
        MatchField(_fields[0], dt.Minute)
        && MatchField(_fields[1], dt.Hour)
        && MatchField(_fields[2], dt.Day)
        && MatchField(_fields[3], dt.Month)
        && MatchField(_fields[4], (int)dt.DayOfWeek);
}
