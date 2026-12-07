// <copyright file="ExtraAttackTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Attacks;

using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using MuDynasty.Launcher.Core.Apply;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Tests.Launch;
using MuDynasty.Launcher.Core.Tests.Transfer;
using MuDynasty.Launcher.Core.Workflow;
using MuDynasty.Launcher.TestKit;

// A test keeps an apply running on another thread while it attacks, and then awaits it.
#pragma warning disable VSTHRD003

/// <summary>Attacks which are not in the table: timing, a second launcher and hard links.</summary>
[TestFixture]
[Category("Attack")]
[Category("Slow")]
[Platform("Win")]
public class ExtraAttackTests
{
    /// <summary>
    /// A library planted after the extra files were inspected and before the game starts. The configuration is
    /// written exactly between both, so the attacker acts there.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task X1ALibraryPlantedAfterTheCheckDoesNotStartTheGameAsync()
    {
        await using var harness = await AttackHarness.InstallAsync().ConfigureAwait(false);
        var planted = harness.Install.GamePath("dinput8.dll");
        var services = AttackHarness.Compose(harness, collection => collection.AddSingleton<IGameConfigStore>(
            _ => new PlantingConfigStore(new IniGameConfigStore(null, harness.ApplicationData), planted)));
        await using (services.ConfigureAwait(false))
        {
            var workflow = services.GetRequiredService<ILauncherWorkflow>();
            await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);
            var playing = false;
            workflow.SnapshotChanged += (_, snapshot) => playing |= snapshot.Phase == LauncherPhase.Playing;

            await workflow.PressAsync().ConfigureAwait(false);
            playing |= File.Exists(harness.Install.GamePath(FakeGame.ReportFile));

            // The removal below deletes every file of the game folder, the planted one too.
            var wasPlanted = File.Exists(planted);
            await FakeGame.RemoveAsync(harness.Install.Layout.GameDirectory).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(wasPlanted, Is.True, "the library was planted before the start");
                Assert.That(playing, Is.False, "the game started with a planted library next to it");
                Assert.That(workflow.Current.Phase, Is.EqualTo(LauncherPhase.BlockedByExtraFiles));
            });
        }
    }

    /// <summary>A second launcher on the same installation must not undo the files of an apply which is running.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task X2ASecondLauncherDoesNotRollBackARunningApplyAsync()
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        var first = engine.NewManifest().AddFile("Main.exe", "MZ one"u8.ToArray(), FileKind.Executable);
        await engine.UpdateAsync(engine.Publish(first)).ConfigureAwait(false);
        var second = engine.NewManifest().AddFile("Main.exe", "MZ two"u8.ToArray(), FileKind.Executable);
        second.Sequence++;
        var plan = await engine.PlanAsync(engine.Publish(second)).ConfigureAwait(false);
        var staged = await engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        using var reached = new ManualResetEventSlim();
        using var proceed = new ManualResetEventSlim();
        var pause = new PausingInjector(ApplyStep.Commit, reached, proceed);
        var running = Task.Run(() => engine.Applier(pause).ApplyAsync(plan, staged, null, CancellationToken.None).AsTask());
        Assert.That(reached.Wait(TimeSpan.FromSeconds(30)), Is.True, "the first launcher reached the commit");

        try
        {
            await engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException)
        {
            // It may refuse, but it must not have touched anything.
        }

        var during = await File.ReadAllTextAsync(engine.Install.GamePath("Main.exe")).ConfigureAwait(false);
        proceed.Set();
        await running.ConfigureAwait(false);

        Assert.That(during, Is.EqualTo("MZ two"), "the second launcher replaced the file under the first one");
    }

    /// <summary>
    /// A partial download which is a hard link to a file elsewhere: resuming appends to that file. It needs a process
    /// of the same user, which could write there anyway.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task X3AHardLinkInTheCacheIsNotWrittenThroughAsync()
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        var builder = engine.NewManifest()
            .AddFile("Main.exe", "MZ a program which is longer than the victim"u8.ToArray(), FileKind.Executable);
        var manifest = engine.Publish(builder);
        var outside = Path.Combine(engine.Install.Root, "victim.txt");
        await File.WriteAllTextAsync(outside, "victim").ConfigureAwait(false);
        var part = Path.Combine(engine.Layout.ObjectsDirectory, manifest.Manifest.Files[0].Object.PackedSha256 + ".part");
        if (!CreateHardLink(part, outside, 0))
        {
            Assert.Ignore("This file system has no hard links.");
        }

        var plan = await engine.PlanAsync(manifest).ConfigureAwait(false);
        try
        {
            await engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or Core.Transfer.ObjectUnavailableException)
        {
            // Refusing the link is a right answer.
        }

        Assert.That(await File.ReadAllTextAsync(outside).ConfigureAwait(false), Is.EqualTo("victim"));
    }

    /// <summary>
    /// V3: the temporary file of the stager, prepared as a hard link to a file elsewhere: unpacking truncates that file
    /// and writes the object into it. It needs a process of the same user, which could write there anyway.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task V3AHardLinkInTheStagedFolderIsNotWrittenThroughAsync()
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        var builder = engine.NewManifest()
            .AddFile("Main.exe", "MZ a program which is longer than the victim"u8.ToArray(), FileKind.Executable);
        var manifest = engine.Publish(builder);
        var outside = Path.Combine(engine.Install.Root, "victim.txt");
        await File.WriteAllTextAsync(outside, "victim").ConfigureAwait(false);
        Directory.CreateDirectory(engine.Layout.StagedDirectory);
        var temporary = Path.Combine(engine.Layout.StagedDirectory, manifest.Manifest.Files[0].Sha256 + ".tmp");
        if (!CreateHardLink(temporary, outside, 0))
        {
            Assert.Ignore("This file system has no hard links.");
        }

        var plan = await engine.PlanAsync(manifest).ConfigureAwait(false);
        try
        {
            await engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or Core.Transfer.ObjectUnavailableException)
        {
            // Refusing the link is a right answer.
        }

        Assert.That(await File.ReadAllTextAsync(outside).ConfigureAwait(false), Is.EqualTo("victim"));
    }

    [DllImport("kernel32.dll", EntryPoint = "CreateHardLinkW", CharSet = CharSet.Unicode, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateHardLink(string link, string existing, nint securityAttributes);

    private sealed class PlantingConfigStore(IGameConfigStore inner, string planted) : IGameConfigStore
    {
        public string GetConfigPath(ClientInfo client) => inner.GetConfigPath(client);

        public ValueTask<GameSettings> ReadAsync(ClientInfo client, CancellationToken cancellationToken)
            => inner.ReadAsync(client, cancellationToken);

        public async ValueTask WriteAsync(
            ClientInfo client, GameSettings settings, ServerEndpoint server, CancellationToken cancellationToken)
        {
            await inner.WriteAsync(client, settings, server, cancellationToken).ConfigureAwait(false);
            await File.WriteAllBytesAsync(planted, "MZ planted late"u8.ToArray(), cancellationToken).ConfigureAwait(false);
        }
    }

    private sealed class PausingInjector(ApplyStep pauseAt, ManualResetEventSlim reached, ManualResetEventSlim proceed)
        : IApplyFaultInjector
    {
        public void BeforeStep(ApplyStep step, string? path)
        {
            if (step == pauseAt)
            {
                reached.Set();
                proceed.Wait(TimeSpan.FromSeconds(60));
            }
        }
    }
}
