using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

[TestClass]
public class ImporterTests
{
    private const string ValidSyslog =
        "<34>1 2026-10-15T12:00:00Z " +
        "server01 LogHub 100 ID47 - Connection failed";

    private const string Date =
        "2026-10-15T12:00:00Z";

    [TestMethod]
    public void SyslogImporterKeepsPriority()
    {
        var record = WithFile(
            ValidSyslog,
            input => new SyslogImporter(
                input, new SyslogParser())
                .Import().Single())
            ?? throw new AssertFailedException(
                "Запись не разобрана");

        Assert.AreEqual(
            34, record.Priority.GetValueOrDefault(-1));

        Assert.AreEqual(
            4, record.Facility.GetValueOrDefault(-1));

        Assert.AreEqual(
            "Critical", record.Severity);
    }

    [TestMethod]
    public void SyslogImporterReturnsNullForInvalidLine()
    {
        var record = WithFile(
            "invalid syslog",
            input => new SyslogImporter(
                input, new SyslogParser())
                .Import().Single());

        Assert.IsNull(record);
    }

    [TestMethod]
    public void CsvImporterReadsQuotedMessage()
    {
        var record = WithFile(
            $"{Date},Error,\"Connection failed, retry\"",
            input => new CsvImporter(input)
                .Import().Single())
            ?? throw new AssertFailedException(
                "CSV не разобран");

        Assert.AreEqual("Error", record.Severity);

        Assert.AreEqual(
            "Connection failed, retry", record.Message);
    }

    [TestMethod]
    public void CsvHookRejectsInvalidRecords()
    {
        string content = string.Join("\n",
            $"{Date},Info,Valid message",
            $"{Date},Unknown,Invalid severity",
            $"{Date},Critical,\"\"");

        var records = WithFile(
            content,
            input => new CsvImporter(input)
                .Import().ToArray());

        Assert.HasCount(3, records);

        Assert.AreEqual(
            "Info", records[0]?.Severity);

        Assert.IsNull(records[1]);
        Assert.IsNull(records[2]);
    }

    [TestMethod]
    public void DefaultHookDoesNotRejectLegacySeverity()
    {
        var importer = new InMemoryImporter(
            new ImportInput(
                $"{Date}|Custom|Default hook"),
            new LegacyParser());

        var record = importer.Import().Single()
            ?? throw new AssertFailedException(
                "Хук отклонил запись");

        Assert.AreEqual("Custom", record.Severity);
    }

    [TestMethod]
    public void InMemoryImporterReadsTwoLines()
    {
        var importer = new InMemoryImporter(
            new ImportInput(
                $"{Date}|Info|First\n" +
                $"{Date}|Error|Second"),
            new LegacyParser());

        var records = importer.Import().ToArray();

        Assert.HasCount(2, records);

        Assert.AreEqual(
            "First", records[0]?.Message);

        Assert.AreEqual(
            "Second", records[1]?.Message);
    }

    [TestMethod]
    public void StrategyChangesResult()
    {
        var settings = new LogSettings(
            "memory", "recording", "Info",
            "plain", "unused", "local");

        var memorySink = new RecordingSink(settings);

        var memoryProcessor = new LogProcessor(
            new InMemoryImporter(
                new ImportInput(
                    $"{Date}|Info|Memory message"),
                new LegacyParser()),
            new SeverityFilter("Info"),
            new PlainFormatter(),
            memorySink);

        var memoryResult = memoryProcessor.Run();

        var csvSink = new RecordingSink(settings);

        var csvResult = WithFile(
            $"{Date},Error,CSV message\n" +
            $"{Date},Unknown,Rejected message",
            input =>
            {
                var processor = new LogProcessor(
                    new CsvImporter(input),
                    new SeverityFilter("Info"),
                    new PlainFormatter(),
                    csvSink);

                return processor.Run();
            });

        Assert.AreEqual(1, memoryResult.Written);
        Assert.AreEqual(0, memoryResult.Skipped);

        Assert.AreEqual(1, csvResult.Written);
        Assert.AreEqual(1, csvResult.Skipped);

        Assert.HasCount(1, memorySink.Messages);
        Assert.HasCount(1, csvSink.Messages);

        StringAssert.Contains(
            memorySink.Messages[0], "Memory message");

        StringAssert.Contains(
            csvSink.Messages[0], "CSV message");
    }

    [TestMethod]
    public void TemplateCallsStepsInOrder()
    {
        var importer = new RecordingImporter();

        var records = importer.Import().ToArray();

        Assert.HasCount(1, records);

        string[] expected =
        {
            "Open",
            "Read",
            "Parse",
            "Validate",
            "Read",
            "Close",
            "Dispose"
        };

        CollectionAssert.AreEqual(
            expected, importer.Calls.ToArray());
    }

    [TestMethod]
    public void TemplateClosesWhenEnumerationStops()
    {
        var importer = new RecordingImporter();

        using (var iterator =
               importer.Import().GetEnumerator())
        {
            Assert.IsTrue(iterator.MoveNext());
        }

        string[] expected =
        {
            "Open",
            "Read",
            "Parse",
            "Validate",
            "Close",
            "Dispose"
        };

        CollectionAssert.AreEqual(
            expected, importer.Calls.ToArray());
    }

    [TestMethod]
    public void CatalogFindsImportersWithoutSwitch()
    {
        Assert.AreEqual(
            typeof(SyslogImporter),
            ImporterCatalog.FindType("syslog"));

        Assert.AreEqual(
            typeof(CsvImporter),
            ImporterCatalog.FindType("csv"));

        Assert.AreEqual(
            typeof(InMemoryImporter),
            ImporterCatalog.FindType("memory"));

        Assert.AreEqual(
            typeof(LegacyImporter),
            ImporterCatalog.FindType("legacy"));
    }

    [TestMethod]
    public void LegacyImporterPreservesResult()
    {
        var records = WithFile(
            $"{Date}|Info|Old message\ninvalid",
            input => new LegacyImporter(
                input, new LegacyParser())
                .Import().ToArray());

        Assert.HasCount(2, records);

        Assert.AreEqual(
            "Old message", records[0]?.Message);

        Assert.IsNull(records[1]);
    }

    private static T WithFile<T>(
        string content,
        Func<ImportInput, T> action)
    {
        string path = Path.GetTempFileName();

        try
        {
            File.WriteAllText(path, content);

            return action(new ImportInput(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    private sealed class RecordingImporter
        : LogImporterBase
    {
        private int _reads;

        public List<string> Calls { get; } = new();

        public RecordingImporter()
            : base(new ImportInput(""))
        {
        }

        protected override TextReader Open()
        {
            _reads = 0;
            Calls.Add("Open");

            return new MockReader(Calls);
        }

        protected override string? Read(
            TextReader reader)
        {
            Calls.Add("Read");

            return _reads++ == 0 ? "example" : null;
        }

        protected override LogRecord? Parse(
            string line)
        {
            Calls.Add("Parse");

            return new LogRecord(null, "Info", line);
        }

        protected override bool Validate(
            LogRecord record)
        {
            Calls.Add("Validate");

            return true;
        }
    }

    private sealed class MockReader(
        List<string> calls) : TextReader
    {
        public override void Close()
        {
            calls.Add("Close");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                calls.Add("Dispose");

            base.Dispose(disposing);
        }
    }
}