namespace LogHub.Graphs;

public sealed class Node(string name)
{
    private readonly List<Node> _dependencies = new();

    public string Name { get; } = name;

    public IReadOnlyList<Node> Dependencies =>
        _dependencies.AsReadOnly();

    internal void AddDependency(Node dependency)
    {
        if (!_dependencies.Contains(dependency))
            _dependencies.Add(dependency);
    }

    public override string ToString()
    {
        return Name;
    }
}