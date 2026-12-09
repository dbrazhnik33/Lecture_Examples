namespace LogHub;

public sealed record LogSettings(
    string Input,
    string Sink,
    string MinSeverity,
    string Format,
    string Output,
    string Connection)
{
    public static LogSettings Load(string? path)
    {
        var values = new Dictionary<string, string>
        {
            ["input"] = "syslog",
            ["sink"] = "console",
            ["minSeverity"] = "Info",
            ["format"] = "plain",
            ["output"] = $"logs-{DateTime.Now:yyyyMMdd}.txt",
            ["connection"] = "local"
        };

        if (path is not null)
        {
            foreach (string raw in File.ReadLines(path))
            {
                string line = raw.Trim();

                if (line.Length == 0 || line.StartsWith('#'))
                    continue;

                int separator = line.IndexOf('=');

                if (separator > 0)
                {
                    string key = line[..separator].Trim();
                    string value = line[(separator + 1)..].Trim();

                    values[key] = value;
                }
            }
        }

        return new LogSettings(
            values["input"],
            values["sink"],
            values["minSeverity"],
            values["format"],
            values["output"],
            values["connection"]);
    }
}