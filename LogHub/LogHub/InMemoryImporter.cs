namespace LogHub;

[ImporterName("memory")]
public sealed class InMemoryImporter(
    ImportInput input,
    ILogParser parser) : LineLogImporter(input)
{
    protected override TextReader Open()
    {
        return new StringReader(Input.Value);
    }

    protected override LogRecord? Parse(string line)
    {
        return parser.Parse(line);
    }
}