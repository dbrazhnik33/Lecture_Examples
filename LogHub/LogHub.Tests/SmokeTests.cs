
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

[TestClass]
public class SmokeTests
{
    [TestMethod]
    public void TestEnvironmentWorks()
    {
        Assert.AreEqual(4, 2 + 2);
    }
}