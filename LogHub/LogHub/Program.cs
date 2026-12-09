using LogHub;

if (args.Length == 0 || args.Length > 2)
{
    Console.WriteLine(
        "Usage: LogHub <log-file> [config-file]");

    return args.Length == 0 ? 0 : 2;
}

string path = args[0];

LogSettings settings = LogSettings.Load(
    args.Length == 2 ? args[1] : null);

ILogParser parser = settings.Input switch
{
    "syslog" => new SyslogParser(),
    "legacy" => new LegacyParser(),
    _ => throw new NotSupportedException(
        $"Unknown input: {settings.Input}")
};

ILogFormatter formatter = settings.Format switch
{
    "plain" => new PlainFormatter(),
    "json" => new JsonFormatter(),
    "csv" => new CsvFormatter(),
    _ => new MessageFormatter()
};

ILogSource source = new FileLogSource(path);

var filter = new SeverityFilter(
    settings.MinSeverity);

ILogSink sink = SinkCatalog.Create(settings);

ProcessResult result;

using (sink as IDisposable)
{
    var processor = new LogProcessor(
        source,
        parser,
        filter,
        formatter,
        sink);

    result = processor.Run();
}

Console.WriteLine(
    $"Записано: {result.Written}, " +
    $"пропущено: {result.Skipped}");

return 0;
