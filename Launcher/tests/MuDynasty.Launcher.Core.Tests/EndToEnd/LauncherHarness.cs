// <copyright file="LauncherHarness.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.EndToEnd;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.DependencyInjection;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.Tests.Launch;
using MuDynasty.Launcher.Core.Workflow;
using MuDynasty.Launcher.TestKit;

/// <summary>
/// The launcher as the application composes it, against a fake CDN and a temporary installation. Only the clock,
/// the root keys, the running processes and the folder of the player's settings are replaced.
/// </summary>
internal sealed class LauncherHarness : IAsyncDisposable
{
    private readonly List<ServiceProvider> _launchers = [];

    private LauncherHarness(FakeCdnServer cdn)
    {
        this.Cdn = cdn;
    }

    /// <summary>Gets the installation.</summary>
    public TempInstall Install { get; } = new();

    /// <summary>Gets the server.</summary>
    public FakeCdnServer Cdn { get; }

    /// <summary>Gets the clock.</summary>
    public FixedTimeProvider Time { get; } = new();

    /// <summary>Gets the running processes.</summary>
    public FakeProcessSnapshot Processes { get; } = new();

    /// <summary>Gets the application data folder of the player.</summary>
    public string ApplicationData => Path.Combine(this.Install.Root, "appdata");

    /// <summary>Starts a server with a keys document.</summary>
    /// <returns>The harness.</returns>
    public static async Task<LauncherHarness> StartAsync()
    {
        var harness = new LauncherHarness(await FakeCdnServer.StartAsync().ConfigureAwait(false));
        harness.Cdn.Add("manifests/keys.json", new KeysBuilder().BuildEnvelope());
        return harness;
    }

    /// <summary>Creates a manifest of the fake game whose packs are on the server.</summary>
    /// <param name="version">The version.</param>
    /// <param name="sequence">The sequence.</param>
    /// <returns>The builder, with the fake game and a critical file.</returns>
    public ManifestBuilder NewVersion(string version, long sequence)
    {
        var builder = new ManifestBuilder { Version = version, Sequence = sequence }.AddFakeGame();
        builder.AddFile("Data/Local/Item.bmd", Encoding.UTF8.GetBytes("item table of " + version), FileKind.Critical);
        builder.BaseUrls.Clear();
        builder.BaseUrls.Add(this.Cdn.UrlOf("packs/").AbsoluteUri);
        return builder;
    }

    /// <summary>Publishes a version on the stable channel.</summary>
    /// <param name="builder">The manifest.</param>
    public void Publish(ManifestBuilder builder)
    {
        this.Cdn.AddPacks(builder.BuildPacks());
        this.Cdn.Add("manifests/stable.json", builder.BuildEnvelope());
    }

    /// <summary>Starts a new launcher, as the player does by opening the application again.</summary>
    /// <returns>Its services.</returns>
    public IServiceProvider Open()
    {
        var options = new LauncherCoreOptions(
            new LauncherEndpoints(
                [this.Cdn.UrlOf("manifests/{channel}.json")],
                this.Cdn.UrlOf("api/server/status"),
                new HashSet<string>(),
                AllowLoopbackHttp: true),
            new TransferOptions(RequestTimeout: TimeSpan.FromSeconds(10), AttemptsPerMirror: 1),
            new LauncherLimits(),
            ManifestChannel.Stable,
            this.Install.Layout.Root,
            0,
            new Version(0, 1, 0),
            [this.Cdn.UrlOf("manifests/keys.json")],
            0,
            []);
        var services = new ServiceCollection();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<TimeProvider>(this.Time);
        services.AddSingleton(TestKeys.RootRing);
        services.AddSingleton<IProcessSnapshotProvider>(this.Processes);
        services.AddSingleton<IGameConfigStore>(_ => new IniGameConfigStore(null, this.ApplicationData));
        services.AddLauncherCore(options);
        var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        this._launchers.Add(provider);
        return provider;
    }

    /// <summary>Opens a launcher and starts its workflow.</summary>
    /// <returns>The workflow.</returns>
    public async Task<ILauncherWorkflow> OpenAndStartAsync()
    {
        var workflow = this.Open().GetRequiredService<ILauncherWorkflow>();
        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);
        return workflow;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        foreach (var launcher in this._launchers)
        {
            await launcher.DisposeAsync().ConfigureAwait(false);
        }

        await this.Cdn.DisposeAsync().ConfigureAwait(false);
        if (Directory.Exists(this.Install.Layout.GameDirectory))
        {
            await FakeGame.RemoveAsync(this.Install.Layout.GameDirectory).ConfigureAwait(false);
        }

        this.Install.Dispose();
    }
}
