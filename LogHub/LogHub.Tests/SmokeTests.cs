
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

[TestClass]
public class SmokeTests
{
    [TestMethod]
    [DataRow(2, 2, 4)]
    public void TestEnvironmentWorks(
        int a, int b, int expected)
    {
        Assert.AreEqual(expected, a + b);
    }
}