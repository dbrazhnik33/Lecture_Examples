using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

[TestClass]
public class ConfigServiceTests
{
    [TestMethod]
    public void ClassicReturnsSameInstance()
    {
        var first = ClassicConfigService.Instance();
        var second = ClassicConfigService.Instance();

        first.SetValue("classic-test", "console");

        Assert.AreSame(first, second);

        Assert.AreEqual(
            "console", second.GetValue("classic-test"));
    }

    [TestMethod]
    public void LazyReturnsSameInstance()
    {
        var first = LazyConfigService.Instance();
        var second = LazyConfigService.Instance();

        first.SetValue("lazy-test", "file");

        Assert.AreSame(first, second);

        Assert.AreEqual(
            "file", second.GetValue("lazy-test"));
    }

    [TestMethod]
    public void OrdinaryInstancesDoNotShareState()
    {
        var first = new ConfigService();
        var second = new ConfigService();

        first.SetValue("sink", "file");

        Assert.AreNotSame(first, second);
        Assert.IsNull(second.GetValue("sink"));
    }

    [TestMethod]
    public void ContainerReturnsSameInstance()
    {
        var services = new ServiceCollection();

        services.AddSingleton<IConfigService, ConfigService>();

        using var provider = services.BuildServiceProvider();

        var first =
            provider.GetRequiredService<IConfigService>();

        var second =
            provider.GetRequiredService<IConfigService>();

        first.SetValue("sink", "console");

        Assert.AreSame(first, second);

        Assert.AreEqual(
            "console", second.GetValue("sink"));
    }

    [TestMethod]
    public void NewContainerDoesNotInheritConfiguration()
    {
        var services = new ServiceCollection();

        services.AddSingleton<IConfigService, ConfigService>();

        using var firstProvider =
            services.BuildServiceProvider();

        using var secondProvider =
            services.BuildServiceProvider();

        var first =
            firstProvider.GetRequiredService<IConfigService>();

        var second =
            secondProvider.GetRequiredService<IConfigService>();

        first.SetValue("sink", "file");

        Assert.AreNotSame(first, second);
        Assert.IsNull(second.GetValue("sink"));
    }

    [TestMethod]
    public void SettingsReadInjectedConfiguration()
    {
        IConfigService config = new ConfigService();

        config.SetValue("sink", "file");
        config.SetValue("minSeverity", "Critical");

        var settings = new LogSettings(config);

        Assert.AreEqual("file", settings.Sink);

        Assert.AreEqual(
            "Critical", settings.MinSeverity);
    }
}