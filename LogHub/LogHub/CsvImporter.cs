using System.Globalization;
using Microsoft.VisualBasic.FileIO;

namespace LogHub;

[ImporterName("csv")]
public sealed class CsvImporter(
    ImportInput input) : LineLogImporter(input)
{
    private static readonly HashSet<string> Levels =
        new(StringComparer.Ordinal)
        {
            "Debug",
            "Info",
            "Notice",
            "Warning",
            "Error",
            "Critical",
            "Alert",
            "Emergency"
        };

    protected override LogRecord? Parse(string line)
    {
        using var reader =
            new TextFieldParser(new StringReader(line));

        reader.TextFieldType = FieldType.Delimited;
        reader.SetDelimiters(",");
        reader.HasFieldsEnclosedInQuotes = true;
        reader.TrimWhiteSpace = false;

        string[]? fields;

        try
        {
            fields = reader.ReadFields();
        }
        catch (MalformedLineException)
        {
            return null;
        }

        if (fields is null || fields.Length != 3)
            return null;

        if (!DateTimeOffset.TryParse(
                fields[0],
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal,
                out var date))
        {
            return null;
        }

        return new LogRecord(
            date.UtcDateTime,
            fields[1].Trim(),
            fields[2]);
    }

    protected override bool Validate(LogRecord record)
    {
        return Levels.Contains(record.Severity)
            && !string.IsNullOrWhiteSpace(record.Message);
    }
}