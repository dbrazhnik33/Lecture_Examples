using System.Reflection;

namespace LogHub;

[AttributeUsage(AttributeTargets.Class)]
public sealed class ImporterNameAttribute(
    string name) : Attribute
{
    public string Name { get; } = name;
}

public static class ImporterCatalog
{
    public static Type FindType(
        string name,
        Assembly? assembly = null)
    {
        assembly ??= typeof(ImporterCatalog).Assembly;

        var type = assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract)
            .Where(t =>
                typeof(ILogImporter).IsAssignableFrom(t))
            .SingleOrDefault(t =>
                string.Equals(
                    t.GetCustomAttribute<ImporterNameAttribute>()?.Name,
                    name,
                    StringComparison.OrdinalIgnoreCase));

        return type ?? throw new NotSupportedException(
            $"Неизвестный импортёр: {name}");
    }
}