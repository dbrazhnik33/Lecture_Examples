using LogHub.Graphs;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

[TestClass]
public class GraphTests
{
    [TestMethod]
    public void DepthFirstHasExpectedOrder()
    {
        var (graph, root) = CreateDiamond();

        CollectionAssert.AreEqual(
            new[] { "A", "B", "D", "C" },
            Names(graph.DepthFirst(root)));
    }

    [TestMethod]
    public void BreadthFirstHasExpectedOrder()
    {
        var (graph, root) = CreateDiamond();

        CollectionAssert.AreEqual(
            new[] { "A", "B", "C", "D" },
            Names(graph.BreadthFirst(root)));
    }

    [TestMethod]
    public void NestedYieldForeachWorks()
    {
        var (graph, root) = CreateDiamond();

        var result = new List<string>();

        foreach (Node service in graph.DepthFirst(root))
        {
            foreach (Node dependency
                     in graph.BreadthFirst(service))
            {
                result.Add(
                    $"{service}>{dependency}");
            }
        }

        CollectionAssert.AreEqual(
            ExpectedPairs(), result.ToArray());
    }

    [TestMethod]
    public void NestedManualForeachWorks()
    {
        var (graph, root) = CreateDiamond();

        var result = new List<string>();

        foreach (Node service
                 in graph.DepthFirstManual(root))
        {
            foreach (Node dependency
                     in graph.BreadthFirstManual(service))
            {
                result.Add(
                    $"{service}>{dependency}");
            }
        }

        CollectionAssert.AreEqual(
            ExpectedPairs(), result.ToArray());
    }

    [TestMethod]
    public void GraphWithCycleDoesNotLoop()
    {
        var (graph, root) = CreateDiamond();

        graph.AddDependency("D", "A");

        string[] dfs = { "A", "B", "D", "C" };
        string[] bfs = { "A", "B", "C", "D" };

        CollectionAssert.AreEqual(
            dfs, Names(graph.DepthFirst(root).Take(5)));

        CollectionAssert.AreEqual(
            bfs, Names(graph.BreadthFirst(root).Take(5)));

        CollectionAssert.AreEqual(
            dfs, Names(
                graph.DepthFirstManual(root).Take(5)));

        CollectionAssert.AreEqual(
            bfs, Names(
                graph.BreadthFirstManual(root).Take(5)));
    }

    [TestMethod]
    public void FindsCyclePath()
    {
        var (graph, root) = CreateDiamond();

        graph.AddDependency("D", "B");

        CollectionAssert.AreEqual(
            new[] { "B", "D", "B" },
            Names(graph.FindCycle(root)));
    }

    [TestMethod]
    public void SharedDependencyIsNotACycle()
    {
        var (graph, root) = CreateDiamond();

        CollectionAssert.AreEqual(
            Array.Empty<string>(),
            Names(graph.FindCycle(root)));
    }

    [TestMethod]
    public void EmptyGraphReturnsNoNodes()
    {
        var graph = new DependencyGraph();

        string[] empty = Array.Empty<string>();

        CollectionAssert.AreEqual(
            empty, Names(graph.DepthFirst(null)));

        CollectionAssert.AreEqual(
            empty, Names(graph.BreadthFirst(null)));

        CollectionAssert.AreEqual(
            empty, Names(graph.DepthFirstManual(null)));

        CollectionAssert.AreEqual(
            empty, Names(graph.BreadthFirstManual(null)));

        CollectionAssert.AreEqual(
            empty, Names(graph.FindCycle(null)));
    }

    [TestMethod]
    public void SingleNodeGraphReturnsOneNode()
    {
        var graph = new DependencyGraph();
        Node root = graph.AddService("A");

        string[] expected = { "A" };

        CollectionAssert.AreEqual(
            expected, Names(graph.DepthFirst(root)));

        CollectionAssert.AreEqual(
            expected, Names(graph.BreadthFirst(root)));

        CollectionAssert.AreEqual(
            expected, Names(graph.DepthFirstManual(root)));

        CollectionAssert.AreEqual(
            expected, Names(graph.BreadthFirstManual(root)));
    }

    [TestMethod]
    public void BothImplementationsReturnSameSequences()
    {
        var (graph, root) = CreateDiamond();

        CollectionAssert.AreEqual(
            Names(graph.DepthFirst(root)),
            Names(graph.DepthFirstManual(root)));

        CollectionAssert.AreEqual(
            Names(graph.BreadthFirst(root)),
            Names(graph.BreadthFirstManual(root)));
    }

    [TestMethod]
    public void ManualEnumeratorsAreIndependent()
    {
        var (graph, root) = CreateDiamond();

        var sequence = graph.DepthFirstManual(root);

        using var first = sequence.GetEnumerator();
        using var second = sequence.GetEnumerator();

        Assert.IsTrue(first.MoveNext());
        Assert.AreEqual("A", first.Current.Name);

        Assert.IsTrue(first.MoveNext());
        Assert.AreEqual("B", first.Current.Name);

        Assert.IsTrue(second.MoveNext());
        Assert.AreEqual("A", second.Current.Name);

        Assert.IsTrue(first.MoveNext());
        Assert.AreEqual("D", first.Current.Name);

        Assert.IsTrue(second.MoveNext());
        Assert.AreEqual("B", second.Current.Name);
    }

    [TestMethod]
    public void ManualResetStartsAgain()
    {
        var (graph, root) = CreateDiamond();

        using var iterator =
            graph.DepthFirstManual(root).GetEnumerator();

        Assert.IsTrue(iterator.MoveNext());
        Assert.IsTrue(iterator.MoveNext());

        Assert.AreEqual("B", iterator.Current.Name);

        iterator.Reset();

        Assert.IsTrue(iterator.MoveNext());
        Assert.AreEqual("A", iterator.Current.Name);
    }

    private static (DependencyGraph Graph, Node Root)
        CreateDiamond()
    {
        var graph = new DependencyGraph();

        graph.AddDependency("A", "B");
        graph.AddDependency("A", "C");
        graph.AddDependency("B", "D");
        graph.AddDependency("C", "D");

        return (graph, graph.AddService("A"));
    }

    private static string[] Names(
        IEnumerable<Node> nodes)
    {
        return nodes
            .Select(node => node.Name)
            .ToArray();
    }

    private static string[] ExpectedPairs()
    {
        return new[]
        {
            "A>A",
            "A>B",
            "A>C",
            "A>D",
            "B>B",
            "B>D",
            "D>D",
            "C>C",
            "C>D"
        };
    }
}