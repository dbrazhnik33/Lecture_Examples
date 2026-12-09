namespace LogHub;

[ImporterName("syslog")]
public sealed class SyslogImporter(
    ImportInput input,
    SyslogParser parser) : LineLogImporter(input)
{
    protected override LogRecord? Parse(string line)
    {
        return parser.Parse(line);
    }
}