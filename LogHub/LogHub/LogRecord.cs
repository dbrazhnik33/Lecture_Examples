namespace LogHub;

public sealed record LogRecord(
    DateTime? Date,
    string Severity,
    string Message,
    int? Priority = null,
    string Host = "-",
    string App = "-",
    string ProcessId = "-",
    string MessageId = "-",
    string StructuredData = "-")
{
    public int? Facility =>
        Priority is int p ? p / 8 : null;

    public int? SyslogSeverity =>
        Priority is int p ? p % 8 : null;
}