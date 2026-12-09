using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

[TestClass]
[DoNotParallelize]
public class SingletonOrderTests
{
    [TestMethod]
    public void A_ClassicWritesSharedState()
    {
        var config = ClassicConfigService.Instance();

        config.SetValue("order-test-key", "file");

        Assert.AreEqual(
            "file", config.GetValue("order-test-key"));
    }

    [TestMethod]
    [Ignore("Демонстрация зависимости тестов от глобального состояния Singleton")]
    public void B_ClassicExpectsCleanState()
    {
        var config = ClassicConfigService.Instance();

        Assert.IsNull(
            config.GetValue("order-test-key"));
    }
}