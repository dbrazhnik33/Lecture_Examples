namespace LogHub;

public abstract class LogImporterBase(
    ImportInput input) : ILogImporter
{
    protected ImportInput Input { get; } = input;

    public IEnumerable<LogRecord?> Import()
    {
        using TextReader reader = Open();

        try
        {
            while (Read(reader) is string line)
            {
                LogRecord? record = Parse(line);

                yield return record is not null
                    && Validate(record)
                    ? record
                    : null;
            }
        }
        finally
        {
            Close(reader);
        }
    }

    protected virtual TextReader Open()
    {
        return File.OpenText(Input.Value);
    }

    protected abstract string? Read(TextReader reader);

    protected abstract LogRecord? Parse(string line);

    protected virtual bool Validate(LogRecord record)
    {
        return true;
    }

    protected virtual void Close(TextReader reader)
    {
        reader.Close();
    }
}

public abstract class LineLogImporter(
    ImportInput input) : LogImporterBase(input)
{
    protected override string? Read(TextReader reader)
    {
        return reader.ReadLine();
    }
}