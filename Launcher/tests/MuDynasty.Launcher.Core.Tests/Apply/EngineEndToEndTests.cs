// <copyright file="EngineEndToEndTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Apply;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Scanning;
using MuDynasty.Launcher.Core.Tests.Transfer;
using MuDynasty.Launcher.TestKit;

/// <summary>The whole engine without the workflow: install, update and repair against the fake CDN.</summary>
[TestFixture]
public class EngineEndToEndTests
{
    /// <summary>Installs B from nothing, updates to C, breaks a file and repairs it.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task InstallsUpdatesAndRepairsAsync()
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        engine.Cdn.Add("manifests/keys.json", new KeysBuilder().BuildEnvelope());
        var versionB = UpdateScenario.VersionB;
        var versionC = new Dictionary<string, string>(versionB, StringComparer.OrdinalIgnoreCase)
        {
            ["Main.exe"] = "MZ version C",
            ["Data/more.bin"] = "added in C",
        };
        versionC.Remove("new/copy.bin");

        var installed = await RunAsync(engine, versionB, 30, ScanMode.Quick).ConfigureAwait(false);
        Assert.That(installed.Fetched, Is.EqualTo(versionB.Count));
        AssertGame(engine, versionB);

        var updated = await RunAsync(engine, versionC, 31, ScanMode.Quick).ConfigureAwait(false);
        Assert.That(updated.Fetched, Is.EqualTo(2));
        AssertGame(engine, versionC);

        await File.WriteAllTextAsync(engine.Install.GamePath("Data/change.bin"), "damaged!").ConfigureAwait(false);
        File.Delete(engine.Install.GamePath("Data/more.bin"));
        var repaired = await RunAsync(engine, versionC, 31, ScanMode.Full).ConfigureAwait(false);
        Assert.That((repaired.Fetched, repaired.Repaired), Is.EqualTo((2, 2)));
        AssertGame(engine, versionC);

        var nothing = await RunAsync(engine, versionC, 31, ScanMode.Full).ConfigureAwait(false);
        Assert.That(nothing.Fetched, Is.Zero);
        Assert.That((await engine.StateStore.LoadAsync(CancellationToken.None).ConfigureAwait(false)).LastSequence, Is.EqualTo(31));
    }

    private static void AssertGame(EngineHarness engine, IReadOnlyDictionary<string, string> files)
        => Assert.That(
            engine.Install.SnapshotGame().ToDictionary(file => file.Key, file => Encoding.UTF8.GetString(file.Value)),
            Is.EquivalentTo(files));

    private static async Task<(int Fetched, int Repaired)> RunAsync(
        EngineHarness engine,
        IReadOnlyDictionary<string, string> files,
        long sequence,
        ScanMode mode)
    {
        var builder = UpdateScenario.Manifest(engine, files, sequence);
        engine.Publish(builder);
        engine.Cdn.Add("manifests/stable.json", builder.BuildEnvelope());
        await engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false);
        VerifiedManifest manifest = await engine.Provider().GetLatestAsync(CancellationToken.None).ConfigureAwait(false);
        var plan = await engine.UpdateAsync(manifest, mode).ConfigureAwait(false);
        return (plan.ToFetch.Count, plan.RepairedCount);
    }
}
