namespace LogHub;

public interface ILogSource
{
    IEnumerable<string> ReadLines();
}

public sealed class FileLogSource(string path)
    : ILogSource
{
    public IEnumerable<string> ReadLines()
    {
        return File.ReadLines(path);
    }
}

public sealed class MemoryLogSource(
    IEnumerable<string> lines) : ILogSource
{
    public IEnumerable<string> ReadLines()
    {
        return lines;
    }
}