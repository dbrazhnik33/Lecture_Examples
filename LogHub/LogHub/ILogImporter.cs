namespace LogHub;

public interface ILogImporter
{
    IEnumerable<LogRecord?> Import();
}

public sealed record ImportInput(string Value);