namespace LogHub;

public sealed record LogSettings(
    string Input,
    string Sink,
    string MinSeverity,
    string Format,
    string Output,
    string Connection)
{
    public LogSettings(IConfigService config)
        : this(
            config.GetValue("input") ?? "syslog",
            config.GetValue("sink") ?? "console",
            config.GetValue("minSeverity") ?? "Info",
            config.GetValue("format") ?? "plain",
            config.GetValue("output")
                ?? $"logs-{DateTime.Now:yyyyMMdd}.txt",
            config.GetValue("connection") ?? "local")
    {
    }
}