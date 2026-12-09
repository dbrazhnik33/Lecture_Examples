namespace LogHub;

public sealed class SeverityFilter(string minimum)
{
    public SeverityFilter(LogSettings settings)
        : this(settings.MinSeverity)
    {
    }

    private static readonly Dictionary<string, int> Ranks =
        new(StringComparer.Ordinal)
        {
            ["Debug"] = 0,
            ["Info"] = 1,
            ["Notice"] = 2,
            ["Warning"] = 3,
            ["Error"] = 4,
            ["Critical"] = 5,
            ["Alert"] = 6,
            ["Emergency"] = 7
        };

    private static int Rank(string level)
    {
        return Ranks.GetValueOrDefault(level, 1);
    }

    public bool Accepts(LogRecord record)
    {
        return Rank(record.Severity) >= Rank(minimum);
    }
}

public sealed record ProcessResult(
    int Written,
    int Skipped);

public sealed class LogProcessor(
    ILogSource source,
    ILogParser parser,
    SeverityFilter filter,
    ILogFormatter formatter,
    ILogSink sink)
{
    public ProcessResult Run()
    {
        int written = 0;
        int skipped = 0;

        foreach (string line in source.ReadLines())
        {
            LogRecord? record = parser.Parse(line);

            if (record is null || !filter.Accepts(record))
            {
                skipped++;
                continue;
            }

            string text = formatter.Format(record);

            sink.Write(record, text);
            written++;
        }

        return new ProcessResult(written, skipped);
    }
}