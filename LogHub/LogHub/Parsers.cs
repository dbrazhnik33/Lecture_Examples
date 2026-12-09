using System.Globalization;
using System.Text.RegularExpressions;

namespace LogHub;

public interface ILogParser
{
    LogRecord? Parse(string line);
}

public sealed class LegacyParser : ILogParser
{
    public LogRecord? Parse(string line)
    {
        int first = line.IndexOf('|');

        if (first < 0)
            return null;

        int second = line.IndexOf('|', first + 1);

        if (second < 0)
            return null;

        if (!DateTime.TryParse(
            line[..first],
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var date))
        {
            return null;
        }

        return new LogRecord(
            date,
            line[(first + 1)..second].Trim(),
            line[(second + 1)..].Trim());
    }
}

public sealed class SyslogParser : ILogParser
{
    private static readonly string[] Levels =
    {
        "Emergency",
        "Alert",
        "Critical",
        "Error",
        "Warning",
        "Notice",
        "Info",
        "Debug"
    };

    private const string SdName =
        @"(?:(?![""=\]])[!-~]){1,32}";

    private const string SdValue =
        @"(?:\\[""\\\]]|[^""\\\]\r\n])*";

    private static readonly Regex Pattern = new(
        @"\A<(?<pri>0|[1-9][0-9]{0,2})>1 " +
        @"(?<time>-|[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(?:\.[0-9]{1,6})?(?:Z|[+-][0-9]{2}:[0-9]{2})) " +
        @"(?<host>[!-~]{1,255}) " +
        @"(?<app>[!-~]{1,48}) " +
        @"(?<pid>[!-~]{1,128}) " +
        @"(?<msgid>[!-~]{1,32}) " +
        @"(?<sd>-|(?:\[" + SdName +
        "(?: " + SdName + "=\"" + SdValue + "\")*" +
        @"\])+)(?: (?<msg>[^\r\n]*))?\z",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));

    public LogRecord? Parse(string line)
    {
        Match match;

        try
        {
            match = Pattern.Match(line);
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }

        if (!match.Success)
            return null;

        int priority = int.Parse(
            match.Groups["pri"].Value,
            CultureInfo.InvariantCulture);

        if (priority > 191)
            return null;

        DateTime? date = null;

        string time = match.Groups["time"].Value;

        if (time != "-")
        {
            if (!DateTimeOffset.TryParse(
                time,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed))
            {
                return null;
            }

            date = parsed.UtcDateTime;
        }

        int severity = priority % 8;

        return new LogRecord(
            date,
            Levels[severity],
            match.Groups["msg"].Value,
            priority,
            match.Groups["host"].Value,
            match.Groups["app"].Value,
            match.Groups["pid"].Value,
            match.Groups["msgid"].Value,
            match.Groups["sd"].Value);
    }
}