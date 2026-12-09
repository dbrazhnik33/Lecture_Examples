namespace LogHub.Graphs;

public static class GraphDemo
{
    public static DependencyGraph CreateGraph()
    {
        var graph = new DependencyGraph();

        graph.AddDependency(
            "LogProcessor", "SyslogImporter");

        graph.AddDependency(
            "LogProcessor", "SeverityFilter");

        graph.AddDependency(
            "LogProcessor", "PlainFormatter");

        graph.AddDependency(
            "LogProcessor", "ConsoleSink");

        graph.AddDependency(
            "SyslogImporter", "ImportInput");

        graph.AddDependency(
            "SyslogImporter", "SyslogParser");

        graph.AddDependency(
            "SeverityFilter", "LogSettings");

        graph.AddDependency(
            "ConsoleSink", "LogSettings");

        graph.AddDependency(
            "LogSettings", "ConfigService");

        return graph;
    }

    public static int Run()
    {
        var graph = CreateGraph();
        Node root = graph.AddService("LogProcessor");

        Console.WriteLine("DFS (yield return):");
        Console.WriteLine(
            string.Join(" -> ", graph.DepthFirst(root)));

        Console.WriteLine("BFS (yield return):");
        Console.WriteLine(
            string.Join(" -> ", graph.BreadthFirst(root)));

        Console.WriteLine("DFS (manual):");
        Console.WriteLine(
            string.Join(" -> ", graph.DepthFirstManual(root)));

        Console.WriteLine("BFS (manual):");
        Console.WriteLine(
            string.Join(" -> ", graph.BreadthFirstManual(root)));

        Console.WriteLine();
        Console.WriteLine("Nested foreach:");

        foreach (Node service in graph.DepthFirst(root))
        {
            foreach (Node dependency
                     in graph.BreadthFirst(service))
            {
                Console.WriteLine(
                    $"{service} -> {dependency}");
            }
        }

        var before = graph.FindCycle(root);

        Console.WriteLine();
        Console.WriteLine(
            $"Cycles before: {before.Count}");

        graph.AddDependency(
            "ConfigService", "LogProcessor");

        var cycle = graph.FindCycle(root);

        Console.WriteLine("Cycle detected:");
        Console.WriteLine(
            string.Join(" -> ", cycle));

        Console.WriteLine("DFS with cycle:");
        Console.WriteLine(
            string.Join(" -> ", graph.DepthFirst(root)));

        Console.WriteLine("BFS with cycle:");
        Console.WriteLine(
            string.Join(" -> ", graph.BreadthFirst(root)));

        return 0;
    }
}