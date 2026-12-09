using System.Collections;

namespace LogHub.Graphs;

internal sealed class TraversalEnumerable(
    Node? root,
    bool breadthFirst) : IEnumerable<Node>
{
    public IEnumerator<Node> GetEnumerator()
    {
        return new TraversalEnumerator(
            root, breadthFirst);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}

internal sealed class TraversalEnumerator
    : IEnumerator<Node>
{
    private readonly Node? _root;
    private readonly bool _breadthFirst;

    private readonly LinkedList<Node> _pending = new();
    private readonly HashSet<Node> _visited = new();

    private Node? _current;
    private bool _disposed;

    public TraversalEnumerator(
        Node? root,
        bool breadthFirst)
    {
        _root = root;
        _breadthFirst = breadthFirst;

        Reset();
    }

    public Node Current =>
        _current ?? throw new InvalidOperationException(
            "Итератор не указывает на элемент.");

    object IEnumerator.Current => Current;

    public bool MoveNext()
    {
        if (_disposed)
            return false;

        _current = null;

        while (_pending.First is { } next)
        {
            Node node = next.Value;
            _pending.RemoveFirst();

            if (!_visited.Add(node))
                continue;

            if (_breadthFirst)
            {
                foreach (Node dependency
                         in node.Dependencies)
                {
                    _pending.AddLast(dependency);
                }
            }
            else
            {
                for (int i = node.Dependencies.Count - 1;
                     i >= 0;
                     i--)
                {
                    _pending.AddFirst(
                        node.Dependencies[i]);
                }
            }

            _current = node;
            return true;
        }

        return false;
    }

    public void Reset()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(
                nameof(TraversalEnumerator));
        }

        _current = null;
        _pending.Clear();
        _visited.Clear();

        if (_root is not null)
            _pending.AddFirst(_root);
    }

    public void Dispose()
    {
        _current = null;
        _pending.Clear();
        _visited.Clear();

        _disposed = true;
    }
}