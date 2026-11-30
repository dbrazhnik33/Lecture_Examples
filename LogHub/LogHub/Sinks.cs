using System.Reflection;

namespace LogHub;

public interface ILogSink
{
    void Write(LogRecord record, string text);
}

[AttributeUsage(AttributeTargets.Class)]
public sealed class SinkNameAttribute(
    string name) : Attribute
{
    public string Name { get; } = name;
}

[SinkName("console")]
public sealed class ConsoleSink : ILogSink
{
    public ConsoleSink(LogSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
    }

    public void Write(LogRecord record, string text)
    {
        if (Console.IsOutputRedirected)
        {
            Console.WriteLine(text);
            return;
        }

        var previous = Console.ForegroundColor;

        try
        {
            Console.ForegroundColor =
                record.Severity is "Error" or "Critical"
                ? ConsoleColor.Red
                : ConsoleColor.Gray;

            Console.WriteLine(text);
        }
        finally
        {
            Console.ForegroundColor = previous;
        }
    }
}

[SinkName("file")]
public sealed class FileSink : ILogSink, IDisposable
{
    private readonly StreamWriter _writer;

    public FileSink(LogSettings settings)
    {
        _writer = new StreamWriter(
            settings.Output,
            append: true);
    }

    public void Write(LogRecord record, string text)
    {
        _writer.WriteLine(text);
        _writer.Flush();
    }

    public void Dispose()
    {
        _writer.Dispose();
    }
}

[SinkName("database")]
public sealed class DemoDatabaseSink : ILogSink, IDisposable
{
    public DemoDatabaseSink(LogSettings settings)
    {
        Console.WriteLine(
            $"[БД] соединение открыто: {settings.Connection}");
    }

    public void Write(LogRecord record, string text)
    {
        Console.WriteLine(
            "[БД] INSERT INTO logs(date, severity, message) " +
            "VALUES(@d, @s, @m) -> " +
            $"{record.Date:O}, {record.Severity}, {text}");
    }

    public void Dispose()
    {
        Console.WriteLine("[БД] соединение закрыто");
    }
}

public static class SinkCatalog
{
    public static ILogSink Create(
        LogSettings settings,
        Assembly? assembly = null)
    {
        assembly ??= typeof(SinkCatalog).Assembly;

        var type = assembly.GetTypes()
            .Where(t => !t.IsAbstract)
            .Where(t => typeof(ILogSink).IsAssignableFrom(t))
            .SingleOrDefault(t =>
                t.GetCustomAttribute<SinkNameAttribute>()?.Name
                == settings.Sink);

        if (type is null)
        {
            throw new NotSupportedException(
                $"Неизвестный приёмник: {settings.Sink}");
        }

        return (ILogSink)(
            Activator.CreateInstance(type, settings)
            ?? throw new InvalidOperationException(
                "Не удалось создать приёмник"));
    }
}