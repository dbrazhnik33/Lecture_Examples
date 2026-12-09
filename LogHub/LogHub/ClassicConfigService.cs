using System.Collections.Concurrent;

namespace LogHub;

public sealed class ClassicConfigService : IConfigService
{
    private static volatile ClassicConfigService? _instance;

    private static readonly object Gate = new();

    private readonly ConcurrentDictionary<string, string>
        _values = new();

    private ClassicConfigService()
    {
    }

    public static ClassicConfigService Instance()
    {
        var current = _instance;

        if (current is not null)
            return current;

        lock (Gate)
        {
            return _instance ??= new ClassicConfigService();
        }
    }

    public string? GetValue(string key)
    {
        return _values.TryGetValue(key, out var value)
            ? value
            : null;
    }

    public void SetValue(string key, string value)
    {
        _values[key] = value;
    }
}