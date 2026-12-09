namespace LogHub;

[ImporterName("legacy")]
public sealed class LegacyImporter(
    ImportInput input,
    ILogParser parser) : LineLogImporter(input)
{
    protected override LogRecord? Parse(string line)
    {
        return parser.Parse(line);
    }
}