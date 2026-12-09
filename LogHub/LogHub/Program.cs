using LogHub;
using Microsoft.Extensions.DependencyInjection;

if (args.Length == 0 || args.Length > 2)
{
    Console.WriteLine(
        "Usage: LogHub <log-file> [config-file]");

    return args.Length == 0 ? 0 : 2;
}

var values = new Dictionary<string, string>
{
    ["input"] = "syslog",
    ["sink"] = "console",
    ["minSeverity"] = "Info",
    ["format"] = "plain",
    ["output"] = $"logs-{DateTime.Now:yyyyMMdd}.txt",
    ["connection"] = "local"
};

if (args.Length == 2)
{
    foreach (string raw in File.ReadLines(args[1]))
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

var services = new ServiceCollection();

services.AddSingleton<IConfigService>(_ =>
{
    var config = new ConfigService();

    foreach (var pair in values)
    {
        config.SetValue(pair.Key, pair.Value);
    }

    return config;
});

services.AddSingleton<LogSettings>();

services.AddSingleton<ILogSource>(
    _ => new FileLogSource(args[0]));

switch (values["input"])
{
    case "syslog":
        services.AddSingleton<ILogParser, SyslogParser>();
        break;

    case "legacy":
        services.AddSingleton<ILogParser, LegacyParser>();
        break;

    default:
        throw new NotSupportedException(
            $"Unknown input: {values["input"]}");
}

switch (values["format"])
{
    case "plain":
        services.AddSingleton<ILogFormatter, PlainFormatter>();
        break;

    case "json":
        services.AddSingleton<ILogFormatter, JsonFormatter>();
        break;

    case "csv":
        services.AddSingleton<ILogFormatter, CsvFormatter>();
        break;

    default:
        services.AddSingleton<ILogFormatter, MessageFormatter>();
        break;
}

services.AddSingleton<SeverityFilter>();

services.AddSingleton(
    typeof(ILogSink),
    SinkCatalog.FindType(values["sink"]));

services.AddTransient<LogProcessor>();

using var provider = services.BuildServiceProvider(
    new ServiceProviderOptions
    {
        ValidateOnBuild = true,
        ValidateScopes = true
    });

var processor =
    provider.GetRequiredService<LogProcessor>();

ProcessResult result = processor.Run();

Console.WriteLine(
    $"Записано: {result.Written}, " +
    $"пропущено: {result.Skipped}");

return 0;