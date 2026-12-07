// <copyright file="AppServicesTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Composition;

using System.IO;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MuDynasty.Launcher.App.Composition;
using MuDynasty.Launcher.App.DesignTime;
using MuDynasty.Launcher.App.Settings;
using MuDynasty.Launcher.App.ViewModels;
using MuDynasty.Launcher.Core.Apply;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Planning;
using MuDynasty.Launcher.Core.Scanning;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.Core.Transfer;
using MuDynasty.Launcher.Core.Workflow;
using MuDynasty.Launcher.TestKit;

/// <summary>The services which the application starts with.</summary>
[TestFixture]
public class AppServicesTests
{
#if DEBUG
    private const bool IsDebugBuild = true;
#else
    private const bool IsDebugBuild = false;
#endif

    private static readonly Type[] EngineServices =
    [
        typeof(DemoOptions), typeof(TimeProvider), typeof(ILoggerFactory), typeof(ILauncherSettingsStore), typeof(LauncherLinks),
        typeof(LauncherCoreOptions), typeof(LauncherLimits), typeof(InstallLayout), typeof(TrustedKeyRing),
        typeof(IKeysReader), typeof(IManifestReader), typeof(IFileHasher), typeof(ILauncherStateStore), typeof(ILocalIndexStore),
        typeof(IManifestProvider), typeof(IFileScanner), typeof(IUpdatePlanner), typeof(IBandwidthLimiter), typeof(IDiskSpaceProbe),
        typeof(IUpdateDownloader), typeof(IUpdateApplier), typeof(IExtraFileInspector), typeof(IQuarantine),
        typeof(IProcessSnapshotProvider), typeof(IProcessInspector), typeof(IAuthenticodeVerifier), typeof(IGameConfigStore),
        typeof(IServerStatusProbe), typeof(IGameProcessDetector), typeof(IGameLauncher), typeof(ILauncherWorkflow),
    ];

    private static string DevKey => "test-root-1:" + Convert.ToBase64String(TestKeys.Root1.ToTrustedKey().PublicKey.Span);

    /// <summary>The container gives every service of the engine, and nothing which only tests need.</summary>
    [Test]
    public void EveryServiceOfTheEngineResolves()
    {
        using var folder = new TempFolder();
        using var services = Build([], debugBuild: false, folder);

        Assert.Multiple(() =>
        {
            foreach (var type in EngineServices)
            {
                Assert.That(services.GetService(type), Is.Not.Null, type.Name);
            }

            Assert.That(services.GetService<IApplyFaultInjector>(), Is.Null);
            Assert.That(services.GetRequiredService<ILauncherWorkflow>(), Is.Not.InstanceOf<FakeLauncherWorkflow>());
            Assert.That(services.GetRequiredService<ILauncherSettingsStore>(), Is.InstanceOf<LauncherSettingsStore>());
            Assert.That(services.GetRequiredService<DemoOptions>().Error, Is.Null);
        });
    }

    /// <summary>The window can be built on the engine.</summary>
    [Test]
    public void TheViewModelStartsOnTheEngine()
    {
        using var folder = new TempFolder();
        using var services = Build([], debugBuild: false, folder);

        using var viewModel = new MainViewModel(
            services.GetRequiredService<ILauncherWorkflow>(),
            services.GetRequiredService<IGameConfigStore>(),
            Moq.Mock.Of<IUiDispatcher>());

        Assert.That(viewModel.State, Is.Not.Null);
    }

    /// <summary>Without options the launcher only trusts what is built into it, over https.</summary>
    [Test]
    public void TheDefaultsAreTheProductionOnes()
    {
        using var folder = new TempFolder();
        using var services = Build([], debugBuild: false, folder);
        var options = services.GetRequiredService<LauncherCoreOptions>();

        Assert.Multiple(() =>
        {
            Assert.That(options.Channel, Is.EqualTo(ManifestChannel.Stable));
            Assert.That(options.InstallRoot, Is.EqualTo(Path.Combine(folder.Path, "MU Dynasty")));
            Assert.That(options.Endpoints.AllowLoopbackHttp, Is.False);
            Assert.That(
                options.Endpoints.ManifestUrls.Select(url => url.OriginalString),
                Is.EqualTo(new[]
                {
                    $"https://{LauncherDefaults.SiteHost}/manifests/{{channel}}.json",
                }));
            Assert.That(options.Endpoints.AllowedHosts, Is.EquivalentTo(new[] { LauncherDefaults.SiteHost, "github.com" }));
            Assert.That(options.KeysUrls.Select(url => url.Scheme), Is.All.EqualTo(Uri.UriSchemeHttps));
            Assert.That(options.PinnedPublishers, Is.Empty);
            Assert.That(services.GetRequiredService<TrustedKeyRing>(), Is.SameAs(TrustedKeyRing.Production));
        });
    }

    /// <summary>The settings of the player reach the engine.</summary>
    [Test]
    public void TheSettingsFileConfiguresTheEngine()
    {
        using var folder = new TempFolder();
        var install = Path.Combine(folder.Path, "elsewhere");
        var settings = Directory.CreateDirectory(Path.Combine(folder.Path, "MU Dynasty"));
        File.WriteAllText(
            Path.Combine(settings.FullName, LauncherSettingsStore.FileName),
            $$"""{ "installFolder": "{{install.Replace("\\", "\\\\", StringComparison.Ordinal)}}", "channel": "test", "maxBytesPerSecond": 1048576 }""");

        using var services = Build([], debugBuild: false, folder);
        var options = services.GetRequiredService<LauncherCoreOptions>();

        Assert.Multiple(() =>
        {
            Assert.That(options.InstallRoot, Is.EqualTo(install));
            Assert.That(options.Channel, Is.EqualTo(ManifestChannel.Test));
            Assert.That(services.GetRequiredService<IBandwidthLimiter>().MaxBytesPerSecond, Is.EqualTo(1048576));
        });
    }

    /// <summary>A build knows whether it accepts the options of developers.</summary>
    [Test]
    public void OnlyADebugBuildIsADebugBuild()
        => Assert.That(AppEnvironment.Current.DebugBuild, Is.EqualTo(IsDebugBuild));

    /// <summary>A Release build refuses the options of a developer server and trusts nothing new.</summary>
    /// <param name="args">The command line.</param>
    [TestCase("--dev-server", "http://127.0.0.1:8080/", "--dev-key", "key")]
    [TestCase("--dev-server", "http://127.0.0.1:8080/")]
    [TestCase("--dev-key", "key")]
    public void ADeveloperServerIsRefusedInRelease(params string[] args)
    {
        using var folder = new TempFolder();
        var given = args.Select(argument => argument == "key" ? DevKey : argument).ToArray();

        using var services = Build(given, debugBuild: false, folder);

        Assert.Multiple(() =>
        {
            Assert.That(services.GetRequiredService<DemoOptions>().Error, Does.Contain("Debug"));
            Assert.That(services.GetRequiredService<ILauncherWorkflow>(), Is.InstanceOf<FakeLauncherWorkflow>());
            Assert.That(services.GetService<LauncherCoreOptions>(), Is.Null);
            Assert.That(services.GetService<TrustedKeyRing>(), Is.Null);
        });
    }

    /// <summary>A Release build does not start with a developer server, however it got there.</summary>
    [Test]
    public void ReleaseFailsAtStartupBeforeRegisteringADeveloperServer()
    {
        using var folder = new TempFolder();
        var developer = new DevServerOptions(new Uri("http://127.0.0.1:8080/"), TestKeys.Root1.ToTrustedKey());
        var services = new ServiceCollection();

        Assert.That(
            () => AppServices.AddEngine(services, developer, TestEnvironments.Configured(false, folder.Path)),
            Throws.InvalidOperationException);
        Assert.Multiple(() =>
        {
            Assert.That(services, Is.Empty);
            Assert.That(Directory.EnumerateFileSystemEntries(folder.Path), Is.Empty);
        });
    }

    /// <summary>
    /// A Release build whose GitHub account or root keys were never filled in composes no engine, writes nothing and
    /// says what to do.
    /// </summary>
    /// <param name="owner">What the source holds.</param>
    /// <param name="rootKeys">Whether root keys are built in.</param>
    /// <param name="missing">What the message names.</param>
    [TestCase(LauncherDefaults.ReleasesOwnerPlaceholder, true, "ReleasesOwner")]
    [TestCase("", true, "ReleasesOwner")]
    [TestCase(TestEnvironments.ReleasesOwner, false, "ProductionKeys.Roots")]
    [TestCase(LauncherDefaults.ReleasesOwnerPlaceholder, false, "ReleasesOwner and ProductionKeys.Roots")]
    public void ReleaseDoesNotStartWhileAValueIsMissing(string owner, bool rootKeys, string missing)
    {
        using var folder = new TempFolder();
        var environment = new AppEnvironment(false, folder.Path) { ReleasesOwner = owner, HasRootKeys = rootKeys };

        using var services = (ServiceProvider)AppServices.Build([], environment);
        var engine = new ServiceCollection();

        Assert.Multiple(() =>
        {
            Assert.That(services.GetRequiredService<DemoOptions>().Error, Does.Contain(missing));
            Assert.That(services.GetService<LauncherCoreOptions>(), Is.Null);
            Assert.That(() => AppServices.AddEngine(engine, null, environment), Throws.InvalidOperationException);
            Assert.That(engine, Is.Empty);
            Assert.That(Directory.EnumerateFileSystemEntries(folder.Path), Is.Empty);
        });
    }

    /// <summary>A Debug build and the demo work without those values.</summary>
    /// <param name="debugBuild">Whether the build accepts the options of developers.</param>
    /// <param name="demo">Whether the demo is asked for.</param>
    [TestCase(true, false)]
    [TestCase(true, true)]
    [TestCase(false, true)]
    public void DebugAndTheDemoNeedNoProductionValues(bool debugBuild, bool demo)
    {
        using var folder = new TempFolder();
        var environment = new AppEnvironment(debugBuild, folder.Path)
        {
            ReleasesOwner = LauncherDefaults.ReleasesOwnerPlaceholder,
            HasRootKeys = false,
        };

        using var services = (ServiceProvider)AppServices.Build(demo ? ["--demo"] : [], environment);

        Assert.Multiple(() =>
        {
            Assert.That(services.GetRequiredService<DemoOptions>().Error, Is.Null);
            Assert.That(services.GetService<ILauncherWorkflow>(), Is.Not.Null);
        });
    }

    /// <summary>Loopback http and other root keys are each refused in Release and accepted in Debug.</summary>
    /// <param name="loopback">Whether loopback http is allowed.</param>
    /// <param name="otherKeys">Whether the ring is not the production one.</param>
    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public void TestTrustIsOnlyForDebugBuilds(bool loopback, bool otherKeys)
    {
        var endpoints = new LauncherEndpoints([], null, new HashSet<string>(), loopback);
        var roots = otherKeys ? new TrustedKeyRing([TestKeys.Root1.ToTrustedKey()]) : TrustedKeyRing.Production;

        Assert.Multiple(() =>
        {
            Assert.That(() => AppServices.EnsureProductionTrust(false, endpoints, roots), Throws.InvalidOperationException);
            Assert.That(() => AppServices.EnsureProductionTrust(true, endpoints, roots), Throws.Nothing);
        });
    }

    /// <summary>A Debug build uses a developer server, with its key and an installation of its own.</summary>
    [Test]
    public void ADeveloperServerIsUsedInDebug()
    {
        using var folder = new TempFolder();

        using var services = Build(["--dev-server", "http://127.0.0.1:8080", "--dev-key", DevKey], debugBuild: true, folder);
        var options = services.GetRequiredService<LauncherCoreOptions>();
        var ring = services.GetRequiredService<TrustedKeyRing>();

        Assert.Multiple(() =>
        {
            Assert.That(services.GetRequiredService<DemoOptions>().Error, Is.Null);
            Assert.That(options.InstallRoot, Is.EqualTo(Path.Combine(folder.Path, "MU Dynasty Dev")));
            Assert.That(options.Endpoints.AllowLoopbackHttp, Is.True);
            Assert.That(options.Endpoints.AllowedHosts, Is.EquivalentTo(new[] { "github.com" }));
            Assert.That(options.Endpoints.ManifestUrls.Single().OriginalString, Is.EqualTo("http://127.0.0.1:8080/manifests/{channel}.json"));
            Assert.That(options.KeysUrls.Single().AbsoluteUri, Is.EqualTo("http://127.0.0.1:8080/manifests/keys.json"));
            Assert.That(ring.TryGet("test-root-1", out _), Is.True);
            Assert.That(ring.Keys, Has.Count.EqualTo(TrustedKeyRing.Production.Keys.Count + 1));
        });
    }

    /// <summary>A developer server is only on this computer, and its two options come together and complete.</summary>
    /// <param name="args">The command line.</param>
    [TestCase("--dev-server", "http://192.168.0.10:8080/", "--dev-key", "key")]
    [TestCase("--dev-server", "https://127.0.0.1:8080/", "--dev-key", "key")]
    [TestCase("--dev-server", "http://user@127.0.0.1:8080/", "--dev-key", "key")]
    [TestCase("--dev-server", "http://127.0.0.1:8080/?a=1", "--dev-key", "key")]
    [TestCase("--dev-server", "nothing", "--dev-key", "key")]
    [TestCase("--dev-server", "http://127.0.0.1:8080/", "--dev-key", "test-root-1:AAAA")]
    [TestCase("--dev-server", "http://127.0.0.1:8080/", "--dev-key", "no-separator")]
    [TestCase("--dev-server", "http://127.0.0.1:8080/")]
    [TestCase("--dev-key", "key")]
    [TestCase("--dev-key", "key", "--dev-server")]
    public void WrongDeveloperOptionsAreRefused(params string[] args)
    {
        using var folder = new TempFolder();
        var given = args.Select(argument => argument == "key" ? DevKey : argument).ToArray();

        using var services = Build(given, debugBuild: true, folder);

        Assert.That(services.GetRequiredService<DemoOptions>().Error, Is.Not.Null.And.Not.Empty);
        Assert.That(services.GetService<LauncherCoreOptions>(), Is.Null);
    }

    /// <summary>The demo mode keeps its fake engine.</summary>
    [Test]
    public void TheDemoDoesNotUseTheEngine()
    {
        using var folder = new TempFolder();

        using var services = Build(["--demo"], debugBuild: false, folder);

        Assert.Multiple(() =>
        {
            Assert.That(services.GetRequiredService<ILauncherWorkflow>(), Is.InstanceOf<FakeLauncherWorkflow>());
            Assert.That(services.GetRequiredService<IGameConfigStore>(), Is.InstanceOf<FakeGameConfigStore>());
            Assert.That(services.GetRequiredService<ILauncherSettingsStore>(), Is.InstanceOf<FakeLauncherSettingsStore>());
            Assert.That(services.GetRequiredService<LauncherLinks>(), Is.EqualTo(new LauncherLinks(null, null)));
            Assert.That(Directory.EnumerateFileSystemEntries(folder.Path), Is.Empty);
        });
    }

    /// <summary>The log says which channel and folder apply, and warns when <c>launcher.json</c> cannot be read.</summary>
    /// <param name="content">The content of the file.</param>
    /// <param name="channel">The channel which applies.</param>
    /// <param name="warned">Whether the file is reported.</param>
    [TestCase("""{ "channel": "test" }""", "Test", false)]
    [TestCase("not json", "Stable", true)]
    public void TheLogShowsWhetherTheSettingsFileApplied(string content, string channel, bool warned)
    {
        using var folder = new TempFolder();
        var install = Path.Combine(folder.Path, "MU Dynasty");
        Directory.CreateDirectory(install);
        File.WriteAllText(Path.Combine(install, "launcher.json"), content, Encoding.UTF8);

        // Disposing the services closes the log file.
        Build([], debugBuild: false, folder).Dispose();

        var log = File.ReadAllText(Directory.GetFiles(Path.Combine(install, "logs")).Single());
        Assert.Multiple(() =>
        {
            Assert.That(log, Does.Contain($"Channel {channel}, installation in "));
            Assert.That(log.Contains("[WRN]", StringComparison.Ordinal), Is.EqualTo(warned), log);
            Assert.That(log.Contains("launcher.json could not be read", StringComparison.Ordinal), Is.EqualTo(warned), log);
        });
    }

    private static ServiceProvider Build(string[] args, bool debugBuild, TempFolder folder)
        => (ServiceProvider)AppServices.Build(args, TestEnvironments.Configured(debugBuild, folder.Path));
}
