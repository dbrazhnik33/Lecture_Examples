namespace LogHub.Graphs;

public sealed class DependencyGraph
{
    private readonly Dictionary<string, Node> _nodes =
        new(StringComparer.Ordinal);

    public Node AddService(string name)
    {
        if (!_nodes.TryGetValue(name, out var node))
        {
            node = new Node(name);
            _nodes.Add(name, node);
        }

        return node;
    }

    public void AddDependency(
        string service,
        string dependency)
    {
        Node from = AddService(service);
        Node to = AddService(dependency);

        from.AddDependency(to);
    }

    public IEnumerable<Node> DepthFirst(Node? root)
    {
        if (root is null)
            yield break;

        var visited = new HashSet<Node>();
        var stack = new Stack<Node>();

        stack.Push(root);

        while (stack.Count > 0)
        {
            Node node = stack.Pop();

            if (!visited.Add(node))
                continue;

            yield return node;

            for (int i = node.Dependencies.Count - 1;
                 i >= 0;
                 i--)
            {
                stack.Push(node.Dependencies[i]);
            }
        }
    }

    public IEnumerable<Node> BreadthFirst(Node? root)
    {
        if (root is null)
            yield break;

        var visited = new HashSet<Node>();
        var queue = new Queue<Node>();

        queue.Enqueue(root);

        while (queue.Count > 0)
        {
            Node node = queue.Dequeue();

            if (!visited.Add(node))
                continue;

            yield return node;

            foreach (Node dependency in node.Dependencies)
            {
                queue.Enqueue(dependency);
            }
        }
    }

    public IEnumerable<Node> DepthFirstManual(Node? root)
    {
        return new TraversalEnumerable(
            root, breadthFirst: false);
    }

    public IEnumerable<Node> BreadthFirstManual(Node? root)
    {
        return new TraversalEnumerable(
            root, breadthFirst: true);
    }

    public IReadOnlyList<Node> FindCycle(Node? root)
    {
        if (root is null)
            return Array.Empty<Node>();

        var visited = new HashSet<Node>();
        var active = new HashSet<Node>();
        var path = new List<Node>();

        return Search(root);

        IReadOnlyList<Node> Search(Node node)
        {
            if (active.Contains(node))
            {
                int start = path.IndexOf(node);

                return path
                    .Skip(start)
                    .Append(node)
                    .ToArray();
            }

            if (!visited.Add(node))
                return Array.Empty<Node>();

            active.Add(node);
            path.Add(node);

            foreach (Node dependency in node.Dependencies)
            {
                var cycle = Search(dependency);

                if (cycle.Count > 0)
                    return cycle;
            }

            path.RemoveAt(path.Count - 1);
            active.Remove(node);

            return Array.Empty<Node>();
        }
    }
}