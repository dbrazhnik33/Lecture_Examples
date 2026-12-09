using System.Globalization;
using System.Text.Json;
using System.Text.Encodings.Web;

namespace LogHub;

public interface ILogFormatter
{
    string Format(LogRecord record);
}

public sealed class PlainFormatter : ILogFormatter
{
    public string Format(LogRecord record)
    {
        string date = record.Date?.ToString(
            "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture) ?? "-";

        string text =
            $"{date} [{record.Severity}]";

        if (record.Priority.HasValue)
        {
            text += $" PRI={record.Priority}" +
                    $" Facility={record.Facility}" +
                    $" Severity={record.SyslogSeverity}";
        }

        return $"{text} {record.Message}";
    }
}

public sealed class JsonFormatter : ILogFormatter
{
    private static readonly JsonSerializerOptions Options =
        new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

    public string Format(LogRecord record)
    {
        return JsonSerializer.Serialize(
            new
            {
                date = record.Date?.ToString("O"),
                level = record.Severity.ToLowerInvariant(),
                message = record.Message
            },
            Options);
    }
}

public sealed class CsvFormatter : ILogFormatter
{
    public string Format(LogRecord record)
    {
        return string.Join(
            ";",
            record.Date?.ToString("O") ?? "-",
            record.Severity,
            record.Message);
    }
}

public sealed class MessageFormatter : ILogFormatter
{
    public string Format(LogRecord record)
    {
        return record.Message;
    }
}