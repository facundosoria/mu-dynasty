// <copyright file="AttackHarness.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Attacks;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.DependencyInjection;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.Tests.EndToEnd;
using MuDynasty.Launcher.Core.Tests.Launch;
using MuDynasty.Launcher.Core.Workflow;
using MuDynasty.Launcher.TestKit;

/// <summary>The victim of the attacks: a launcher with an installed version, as the player has it.</summary>
internal static class AttackHarness
{
    /// <summary>The critical file of every version.</summary>
    public const string Critical = "Data/Local/Item.bmd";

    /// <summary>The sequence of the version which <see cref="InstallAsync"/> installs.</summary>
    public const long InstalledSequence = 20;

    /// <summary>Starts a server, publishes a version and installs it.</summary>
    /// <returns>The harness. The workflow which installed it is gone, as if the player closed the launcher.</returns>
    public static async Task<LauncherHarness> InstallAsync()
    {
        var harness = await LauncherHarness.StartAsync().ConfigureAwait(false);
        harness.Publish(harness.NewVersion("1.0.0", InstalledSequence));
        var workflow = await harness.OpenAndStartAsync().ConfigureAwait(false);
        await workflow.ExecutePrimaryActionAsync(CancellationToken.None).ConfigureAwait(false);
        Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.Ready), "the installation before the attack");
        return harness;
    }

    /// <summary>Opens a launcher whose services the attack can replace or wrap.</summary>
    /// <param name="harness">The server and installation.</param>
    /// <param name="replace">Registrations which win over the ones of the engine.</param>
    /// <returns>The services, which the caller disposes.</returns>
    public static ServiceProvider Compose(LauncherHarness harness, Action<IServiceCollection> replace)
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<TimeProvider>(harness.Time);
        services.AddSingleton(TestKeys.RootRing);
        services.AddSingleton<IProcessSnapshotProvider>(harness.Processes);
        services.AddSingleton<IGameConfigStore>(_ => new IniGameConfigStore(null, harness.ApplicationData));
        replace(services);
        services.AddLauncherCore(Options(harness));
        return services.BuildServiceProvider();
    }

    /// <summary>Gets the options of a launcher against the server of the harness.</summary>
    /// <param name="harness">The server and installation.</param>
    /// <returns>The options.</returns>
    public static LauncherCoreOptions Options(LauncherHarness harness) => new(
        new LauncherEndpoints(
            [harness.Cdn.UrlOf("manifests/{channel}.json")],
            null,
            new HashSet<string>(),
            AllowLoopbackHttp: true),
        new TransferOptions(RequestTimeout: TimeSpan.FromSeconds(10), AttemptsPerMirror: 1),
        new LauncherLimits(),
        ManifestChannel.Stable,
        harness.Install.Layout.Root,
        0,
        new Version(0, 1, 0),
        [harness.Cdn.UrlOf("manifests/keys.json")],
        0,
        []);

    /// <summary>Presses the main button.</summary>
    /// <param name="workflow">The launcher.</param>
    /// <returns>The task.</returns>
    public static Task PressAsync(this ILauncherWorkflow workflow)
        => workflow.ExecutePrimaryActionAsync(CancellationToken.None);

    /// <summary>Asserts that the fake game never started in this installation.</summary>
    /// <param name="harness">The installation.</param>
    public static void AssertTheGameNeverStarted(LauncherHarness harness)
        => Assert.That(File.Exists(harness.Install.GamePath(FakeGame.ReportFile)), Is.False, "the game was started");

    /// <summary>Waits until the started game ended, so that its files can be removed.</summary>
    /// <param name="harness">The installation.</param>
    /// <returns>The lines of the report of the game.</returns>
    public static Task<string[]> ReportAsync(LauncherHarness harness) => FakeGame.ReportAsync(harness.Install.Layout.GameDirectory);

    /// <summary>Signs a manifest and puts it, with its packs, on the stable channel of the server.</summary>
    /// <param name="harness">The server.</param>
    /// <param name="builder">The manifest.</param>
    /// <param name="signers">Who signs it; the two publishing keys without any.</param>
    public static void PublishSigned(LauncherHarness harness, ManifestBuilder builder, params TestKey[] signers)
    {
        harness.Cdn.AddPacks(builder.BuildPacks());
        harness.Cdn.Add("manifests/stable.json", builder.BuildEnvelope(signers));
    }

    /// <summary>Reads a manifest with the real reader, as the launcher does.</summary>
    /// <param name="envelope">The bytes of the server.</param>
    /// <param name="keys">The keys document.</param>
    /// <param name="minimumSequence">The lowest accepted sequence.</param>
    /// <param name="channel">The channel of the launcher.</param>
    /// <param name="limits">Other limits.</param>
    /// <returns>The manifest.</returns>
    public static VerifiedManifest Read(
        byte[] envelope,
        KeysBuilder? keys = null,
        long minimumSequence = 0,
        ManifestChannel channel = ManifestChannel.Stable,
        LauncherLimits? limits = null)
        => ManifestReaderFactory.Create(TestKeys.RootRing, limits ?? new LauncherLimits()).Read(
            envelope,
            new ManifestReadOptions(channel, minimumSequence, TestClock.Now, TestClock.Tolerance),
            (keys ?? new KeysBuilder()).BuildVerified());

    /// <summary>Gets why the reader refused a manifest, and fails if it accepted it.</summary>
    /// <param name="read">The attempt to read.</param>
    /// <returns>The reason.</returns>
    public static ManifestRejectionReason RejectionOf(Func<VerifiedManifest> read)
        => Assert.Throws<ManifestRejectedException>(() => read())!.Reason;
}
