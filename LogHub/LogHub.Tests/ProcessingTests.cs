using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

[TestClass]
public class ProcessingTests
{
    private const string ValidSyslog =
        "<34>1 2026-10-15T12:00:00Z " +
        "server01 LogHub 100 ID47 - Connection failed";

    [TestMethod]
    public void SyslogParserExtractsPriority()
    {
        var record = new SyslogParser().Parse(ValidSyslog)
            ?? throw new AssertFailedException(
                "Запись не разобрана");

        Assert.AreEqual(
            34, record.Priority.GetValueOrDefault(-1));

        Assert.AreEqual(
            4, record.Facility.GetValueOrDefault(-1));

        Assert.AreEqual(
            2, record.SyslogSeverity.GetValueOrDefault(-1));

        Assert.AreEqual("Critical", record.Severity);
    }

    [TestMethod]
    public void SyslogParserExtractsMessageAndHost()
    {
        var record = new SyslogParser().Parse(ValidSyslog)
            ?? throw new AssertFailedException(
                "Запись не разобрана");

        Assert.AreEqual("server01", record.Host);
        Assert.AreEqual("LogHub", record.App);
        Assert.AreEqual("100", record.ProcessId);
        Assert.AreEqual("ID47", record.MessageId);

        Assert.AreEqual(
            "Connection failed", record.Message);
    }

    [TestMethod]
    public void SyslogParserRejectsPriorityAbove191()
    {
        string line = ValidSyslog.Replace(
            "<34>", "<192>");

        Assert.IsNull(new SyslogParser().Parse(line));
    }

    [TestMethod]
    public void SyslogParserRejectsMalformedLine()
    {
        Assert.IsNull(
            new SyslogParser().Parse("incorrect line"));
    }

    [TestMethod]
    public void SyslogParserRejectsInvalidTimestamp()
    {
        string line = ValidSyslog.Replace(
            "2026-10-15T12:00:00Z", "bad-date");

        Assert.IsNull(new SyslogParser().Parse(line));
    }

    [TestMethod]
    public void SyslogParserSupportsStructuredData()
    {
        string line =
            "<165>1 2026-10-15T12:00:00Z " +
            "server01 LogHub 100 ID47 " +
            "[example@32473 event=\"login\"] Message";

        var record = new SyslogParser().Parse(line)
            ?? throw new AssertFailedException(
                "Запись не разобрана");

        Assert.AreEqual(
            "[example@32473 event=\"login\"]",
            record.StructuredData);

        Assert.AreEqual("Message", record.Message);
        Assert.AreEqual("Notice", record.Severity);
    }

    [TestMethod]
    public void SyslogParserSupportsMissingTimestamp()
    {
        var record = new SyslogParser().Parse(
            "<191>1 - host app - - - Debug message")
            ?? throw new AssertFailedException(
                "Запись не разобрана");

        Assert.IsNull(record.Date);

        Assert.AreEqual(
            23, record.Facility.GetValueOrDefault(-1));

        Assert.AreEqual(
            7, record.SyslogSeverity.GetValueOrDefault(-1));

        Assert.AreEqual("Debug", record.Severity);
    }

    [TestMethod]
    public void LegacyParserKeepsMessageAfterSecondSeparator()
    {
        var record = new LegacyParser().Parse(
            "2026-01-15T10:00:00|Info|Part1|Part2")
            ?? throw new AssertFailedException(
                "Запись не разобрана");

        Assert.AreEqual(
            "Part1|Part2", record.Message);
    }

    [TestMethod]
    public void SeverityFilterRejectsDebugAtInfoThreshold()
    {
        var filter = new SeverityFilter("Info");

        var record = new LogRecord(
            null, "Debug", "debug message");

        Assert.IsFalse(filter.Accepts(record));
    }

    [TestMethod]
    public void ProcessorWritesValidRecordToInjectedSink()
    {
        var sink = new RecordingSink(TestSettings());

        var processor = new LogProcessor(
            new InMemoryImporter(
                new ImportInput(ValidSyslog),
                new SyslogParser()),
            new SeverityFilter("Info"),
            new PlainFormatter(),
            sink);

        ProcessResult result = processor.Run();

        Assert.AreEqual(1, result.Written);
        Assert.AreEqual(0, result.Skipped);

        Assert.HasCount(1, sink.Messages);

        StringAssert.Contains(
            sink.Messages[0], "PRI=34");
    }

    [TestMethod]
    public void ProcessorPreservesLegacyCounters()
    {
        string[] lines =
        {
            "2026-01-15T10:00:00|Debug|Debug message",
            "2026-01-15T10:00:01|Info|Info message",
            "invalid line",
            "2026-01-15T10:00:02|Error|Error message",
            "2026-01-15T10:00:03|Critical|Critical message"
        };

        var sink = new RecordingSink(TestSettings());

        var processor = new LogProcessor(
            new InMemoryImporter(
                new ImportInput(string.Join("\n", lines)),
                new LegacyParser()),
            new SeverityFilter("Info"),
            new PlainFormatter(),
            sink);

        ProcessResult result = processor.Run();

        Assert.AreEqual(3, result.Written);
        Assert.AreEqual(2, result.Skipped);

        Assert.HasCount(3, sink.Messages);

        StringAssert.Contains(
            sink.Messages[0], "[Info]");

        StringAssert.Contains(
            sink.Messages[1], "[Error]");

        StringAssert.Contains(
            sink.Messages[2], "[Critical]");
    }

 [TestMethod]
public void SinkCatalogFindsNewSinkWithoutSwitch()
{
    var services = new ServiceCollection();

    var settings = TestSettings();

    services.AddSingleton(settings);

    services.AddSingleton(
        typeof(ILogSink),
        SinkCatalog.FindType(
            settings.Sink,
            typeof(RecordingSink).Assembly));

    using var provider = services.BuildServiceProvider();

    var sink = provider.GetRequiredService<ILogSink>();

    Assert.IsInstanceOfType<RecordingSink>(sink);

    sink.Write(
        new LogRecord(null, "Info", "test"),
        "formatted message");

    var recording = (RecordingSink)sink;

    Assert.HasCount(1, recording.Messages);

    Assert.AreEqual(
        "formatted message", recording.Messages[0]);
}

    private static LogSettings TestSettings()
    {
        return new LogSettings(
            "syslog",
            "recording",
            "Info",
            "plain",
            "unused",
            "unused");
    }
}

[SinkName("recording")]
public sealed class RecordingSink : ILogSink
{
    public List<string> Messages { get; } = new();

    public RecordingSink(LogSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
    }

    public void Write(LogRecord record, string text)
    {
        Messages.Add(text);
    }
}