// <copyright file="ContractDataTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Architecture;

using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Planning;
using MuDynasty.Launcher.Core.Scanning;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks the computed values of the contract records.</summary>
[TestFixture]
public class ContractDataTests
{
    /// <summary>The folders of an installation follow the plan.</summary>
    [Test]
    public void LayoutFoldersAreBelowTheRoot()
    {
        var layout = new InstallLayout(@"C:\mu");

        Assert.Multiple(() =>
        {
            Assert.That(layout.GameDirectory, Is.EqualTo(@"C:\mu\game"));
            Assert.That(layout.ObjectsDirectory, Is.EqualTo(@"C:\mu\cache\objects"));
            Assert.That(layout.PacksDirectory, Is.EqualTo(@"C:\mu\cache\packs"));
            Assert.That(layout.StagedDirectory, Is.EqualTo(@"C:\mu\cache\staged"));
            Assert.That(layout.QuarantineDirectory, Is.EqualTo(@"C:\mu\state\quarantine"));
            Assert.That(layout.BackupDirectory, Is.EqualTo(@"C:\mu\state\backup"));
            Assert.That(layout.LogsDirectory, Is.EqualTo(@"C:\mu\logs"));
            Assert.That(layout.IndexPath, Is.EqualTo(@"C:\mu\state\index.json"));
            Assert.That(layout.StatePath, Is.EqualTo(@"C:\mu\state\launcher-state.json"));
            Assert.That(layout.KeysCachePath, Is.EqualTo(@"C:\mu\state\keys.json"));
            Assert.That(layout.JournalPath, Is.EqualTo(@"C:\mu\state\apply.journal"));
        });
    }

    /// <summary>Creating a layout makes its folders.</summary>
    [Test]
    public void EnsureCreatedMakesTheFolders()
    {
        using var install = new TempInstall();

        install.Layout.EnsureCreated();

        Assert.That(install.Layout.PacksDirectory, Does.Exist);
        Assert.That(install.Layout.StateDirectory, Does.Exist);
    }

    /// <summary>A scan is all right only if every finding is.</summary>
    /// <param name="state">The state of the second file.</param>
    /// <param name="expected">The expected value.</param>
    [TestCase(FileState.Ok, true)]
    [TestCase(FileState.Missing, false)]
    [TestCase(FileState.Modified, false)]
    public void ScanReportAllOk(FileState state, bool expected)
    {
        var files = new ManifestBuilder().BuildVerified().Manifest.Files;
        var report = new ScanReport(
            ScanMode.Quick,
            [new FileFinding(files[0], FileState.Ok), new FileFinding(files[1], state)],
            new Dictionary<ManifestPath, LocalFileRecord>());

        Assert.That(report.AllOk, Is.EqualTo(expected));
    }

    /// <summary>A plan is empty when nothing is fetched or deleted.</summary>
    [Test]
    public void UpdatePlanIsEmpty()
    {
        var target = new ManifestBuilder().BuildVerified();
        var plan = new UpdatePlan(target, [], [], new Dictionary<ManifestPath, LocalFileRecord>(), 0, 0);

        Assert.That(plan.IsEmpty, Is.True);
        Assert.That(plan.RepairedCount, Is.Zero);
        Assert.That((plan with { ToDelete = [ManifestPath.Create("a")] }).IsEmpty, Is.False);
        Assert.That((plan with { ToFetch = target.Manifest.Files, RepairedCount = 2 }).RepairedCount, Is.EqualTo(2));
    }

    /// <summary>The documented defaults of the options.</summary>
    [Test]
    public void OptionDefaults()
    {
        var limits = new LauncherLimits();

        Assert.That(new TransferOptions().RequestTimeout, Is.EqualTo(TimeSpan.FromSeconds(30)));
        Assert.That(new TransferOptions(RequestTimeout: TimeSpan.FromSeconds(1)).RequestTimeout, Is.EqualTo(TimeSpan.FromSeconds(1)));
        Assert.That(limits.MaxKeysBytes, Is.EqualTo(65536));
        Assert.That(limits.MaxStatusBytes, Is.EqualTo(65536));
        Assert.That(limits.MaxFiles, Is.EqualTo(30000));
        Assert.That(limits.MaxEnvelopeBytes, Is.EqualTo(16 * 1024 * 1024));
    }
}
