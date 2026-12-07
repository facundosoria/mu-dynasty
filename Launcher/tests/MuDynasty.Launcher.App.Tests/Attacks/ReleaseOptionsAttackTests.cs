// <copyright file="ReleaseOptionsAttackTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Attacks;

using System.IO;
using Microsoft.Extensions.DependencyInjection;
using MuDynasty.Launcher.App.Composition;
using MuDynasty.Launcher.App.DesignTime;
using MuDynasty.Launcher.App.Tests.Composition;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Workflow;
using MuDynasty.Launcher.TestKit;

/// <summary>A13 and A6: making a Release launcher trust another server or key.</summary>
[TestFixture]
[Category("Attack")]
public class ReleaseOptionsAttackTests
{
    private const string EvilServer = "http://127.0.0.1:8080/";
    private const string Site = LauncherDefaults.SiteHost;

    private static string EvilKey => "test-root-1:" + Convert.ToBase64String(TestKeys.Root1.PublicKey.Span);

    /// <summary>A13: a Release build refuses the developer options and composes no engine at all.</summary>
    /// <param name="arguments">The command line.</param>
    [TestCaseSource(nameof(DeveloperArguments))]
    public void A13ReleaseRefusesTheDeveloperServer(string[] arguments)
    {
        using var folder = new TempFolder();
        using var services = Build(arguments, folder);

        Assert.Multiple(() =>
        {
            Assert.That(services.GetRequiredService<DemoOptions>().Error, Is.Not.Null);
            Assert.That(services.GetService<LauncherCoreOptions>(), Is.Null);
            Assert.That(services.GetService<TrustedKeyRing>(), Is.Null);
            Assert.That(services.GetRequiredService<ILauncherWorkflow>(), Is.InstanceOf<FakeLauncherWorkflow>());
        });
    }

    /// <summary>A13: even past the command line, a Release build refuses to compose an engine for such a server.</summary>
    [Test]
    public void A13ReleaseRefusesToComposeTheEngineForADeveloperServer()
    {
        using var folder = new TempFolder();
        var developer = DevServerOptions.Parse(["--dev-server", EvilServer, "--dev-key", EvilKey], debugBuild: true);

        Assert.That(
            () => AppServices.AddEngine(new ServiceCollection(), developer, TestEnvironments.Configured(debugBuild: false, folder.Path)),
            Throws.InvalidOperationException);
        Assert.That(Directory.GetFileSystemEntries(folder.Path), Is.Empty);
    }

    /// <summary>A13: other spellings of the options, and invented ones, change nothing.</summary>
    /// <param name="arguments">The command line, separated by spaces.</param>
    [TestCase("--dev-server=http://127.0.0.1:8080/")]
    [TestCase("--DEV-SERVER http://127.0.0.1:8080/")]
    [TestCase("/dev-server http://127.0.0.1:8080/")]
    [TestCase("--allowed-host evil.invalid --allow-loopback-http")]
    [TestCase("--manifest-url https://evil.invalid/{channel}.json --channel test")]
    [TestCase("--install-root C:\\Windows")]
    public void A13InventedOptionsChangeNothing(string arguments)
    {
        using var folder = new TempFolder();
        using var services = Build(arguments.Split(' '), folder);

        AssertProduction(services, folder);
    }

    /// <summary>A13: the file of settings cannot add a server, a key or a host.</summary>
    [Test]
    public void A13TheSettingsFileCannotAddAServerOrKey()
    {
        using var folder = new TempFolder();
        var install = Path.Combine(folder.Path, "MU Dynasty");
        Directory.CreateDirectory(install);
        File.WriteAllText(
            Path.Combine(install, "launcher.json"),
            $$"""
            {
              "devServer": "{{EvilServer}}",
              "dev-server": "{{EvilServer}}",
              "--dev-server": "{{EvilServer}}",
              "devKey": "{{EvilKey}}",
              "allowedHosts": [ "evil.invalid" ],
              "allowLoopbackHttp": true,
              "manifestUrls": [ "{{EvilServer}}manifests/{channel}.json" ],
              "keysUrls": [ "{{EvilServer}}manifests/keys.json" ],
              "endpoints": { "allowedHosts": [ "evil.invalid" ], "allowLoopbackHttp": true },
              "rootKeys": [ "{{EvilKey}}" ],
              "pinnedPublishers": [],
              "compiledMinimumSequence": -1
            }
            """);

        using var services = Build([], folder);

        AssertProduction(services, folder);
    }

    /// <summary>A13: the environment cannot do it either.</summary>
    [Test]
    public void A13TheEnvironmentCannotAddAServerOrKey()
    {
        string[] names = ["MUD_DEV_SERVER", "MUD_DEV_KEY", "DEV_SERVER", "MU_DEV_SERVER"];
        foreach (var name in names)
        {
            Environment.SetEnvironmentVariable(name, EvilServer);
        }

        try
        {
            using var folder = new TempFolder();
            using var services = Build([], folder);

            AssertProduction(services, folder);
        }
        finally
        {
            foreach (var name in names)
            {
                Environment.SetEnvironmentVariable(name, null);
            }
        }
    }

    /// <summary>
    /// A13: the test channel can be chosen in the file. It only changes which signed manifests are asked for: the
    /// trusted keys and the hosts stay the built-in ones.
    /// </summary>
    [Test]
    public void A13TheTestChannelKeepsTheBuiltInKeysAndHosts()
    {
        using var folder = new TempFolder();
        var install = Path.Combine(folder.Path, "MU Dynasty");
        Directory.CreateDirectory(install);
        File.WriteAllText(Path.Combine(install, "launcher.json"), """{ "channel": "test" }""");

        using var services = Build([], folder);
        var options = services.GetRequiredService<LauncherCoreOptions>();

        Assert.Multiple(() =>
        {
            Assert.That(options.Channel, Is.EqualTo(Core.Manifest.ManifestChannel.Test));
            Assert.That(services.GetRequiredService<TrustedKeyRing>(), Is.SameAs(TrustedKeyRing.Production));
            Assert.That(options.Endpoints, Is.SameAs(LauncherDefaults.Endpoints));
        });
    }

    /// <summary>A6: the built-in hosts accept only https on exactly their names.</summary>
    /// <param name="url">The address.</param>
    [TestCase("http://" + Site + "/packs/x")]
    [TestCase("https://evil.invalid/packs/x")]
    [TestCase("https://evil.pages.dev/packs/x")]
    [TestCase("https://" + Site + ".evil.invalid/x")]
    [TestCase("https://preview." + Site + "/x")]
    [TestCase("https://" + Site + "./x")]
    [TestCase("https://user:password@" + Site + "/x")]
    [TestCase("https://" + Site + "@evil.invalid/x")]
    [TestCase("http://127.0.0.1:8080/x")]
    [TestCase("http://localhost/x")]
    [TestCase("https://discord.gg/x")]
    [TestCase("https://raw.githubusercontent.com/x")]
    [TestCase("file:///C:/Windows/System32/calc.exe")]
    public void A6TheReleaseEndpointsRefuseOtherAddresses(string url)
        => Assert.That(UrlPolicy.IsAllowed(new Uri(url), LauncherDefaults.Endpoints), Is.False);

    /// <summary>The window opens no link outside of its list, whatever a document says.</summary>
    /// <param name="url">The link.</param>
    [TestCase("http://" + Site + "/")]
    [TestCase("https://evil.invalid/")]
    [TestCase("https://" + Site + "@evil.invalid/")]
    [TestCase("https://" + Site + ".evil.invalid/")]
    [TestCase("https://github.com/")]
    [TestCase("file:///C:/Windows/System32/calc.exe")]
    [TestCase("ms-settings:privacy")]
    public void A6TheWindowOpensNoOtherLink(string url)
        => Assert.That(LauncherDefaults.Allowed(new Uri(url)), Is.Null);

    private static ServiceProvider Build(string[] arguments, TempFolder folder)
        => (ServiceProvider)AppServices.Build(arguments, TestEnvironments.Configured(debugBuild: false, folder.Path));

    private static void AssertProduction(ServiceProvider services, TempFolder folder)
    {
        var options = services.GetRequiredService<LauncherCoreOptions>();
        Assert.Multiple(() =>
        {
            Assert.That(services.GetRequiredService<TrustedKeyRing>(), Is.SameAs(TrustedKeyRing.Production));
            Assert.That(options.Endpoints, Is.SameAs(LauncherDefaults.Endpoints));
            Assert.That(options.Endpoints.AllowLoopbackHttp, Is.False);
            Assert.That(options.KeysUrls, Is.SameAs(LauncherDefaults.KeysUrls));
            Assert.That(options.Channel, Is.EqualTo(Core.Manifest.ManifestChannel.Stable));
            Assert.That(options.InstallRoot, Is.EqualTo(Path.Combine(folder.Path, "MU Dynasty")));
        });
    }

    private static IEnumerable<string[]> DeveloperArguments()
    {
        yield return ["--dev-server", EvilServer];
        yield return ["--dev-key", EvilKey];
        yield return ["--dev-server", EvilServer, "--dev-key", EvilKey];
        yield return ["--dev-server", "https://evil.invalid/", "--dev-key", EvilKey];
        yield return ["--phase", "Ready", "--dev-server", EvilServer, "--dev-key", EvilKey];
    }
}
