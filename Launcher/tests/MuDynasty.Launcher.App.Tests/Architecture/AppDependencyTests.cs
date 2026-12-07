// <copyright file="AppDependencyTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Architecture;

using Microsoft.Extensions.Logging;
using MuDynasty.Launcher.App.Composition;
using MuDynasty.Launcher.App.Tests.Composition;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks the limits of the application project.</summary>
[TestFixture]
public class AppDependencyTests
{
    /// <summary>The application references neither the publisher nor the TestKit.</summary>
    [Test]
    public void AppReferencesNeitherPublisherNorTestKit()
    {
        var references = typeof(AppServices).Assembly.GetReferencedAssemblies().Select(name => name.Name!).ToList();

        Assert.That(references, Has.None.EqualTo("mud-publish"));
        Assert.That(references, Has.None.EqualTo("MuDynasty.Launcher.TestKit"));
    }

    /// <summary>The composition offers logging.</summary>
    [Test]
    public void CompositionRegistersLogging()
    {
        using var folder = new TempFolder();
        var services = AppServices.Build([], TestEnvironments.Configured(false, folder.Path));
        using var disposable = services as IDisposable;

        Assert.That(services.GetService(typeof(ILoggerFactory)), Is.Not.Null);
    }

    /// <summary>No test key is compiled into the application as a root key.</summary>
    [Test]
    public void NoTestKeyIsARootKey()
        => Assert.That(TestKeys.All.Where(key => TrustedKeyRing.Production.TryGet(key.KeyId, out _)), Is.Empty);
}
