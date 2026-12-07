// <copyright file="LauncherUpdateGateTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.SelfUpdate;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.SelfUpdate;
using MuDynasty.Launcher.TestKit;

/// <summary>The whole table of the rule which accepts a launcher update.</summary>
[TestFixture]
public class LauncherUpdateGateTests
{
    private static readonly string Published = new('a', Sha256Hash.Length * 2);
    private static readonly string Other = new('b', Sha256Hash.Length * 2);

    /// <summary>Every combination of the running version, the manifest and the offer.</summary>
    /// <param name="running">The running version.</param>
    /// <param name="manifest">The version of the launcher block; <see langword="null"/> omits the block.</param>
    /// <param name="offered">The offered version; <see langword="null"/> means no offer.</param>
    /// <param name="samePackage">Whether the offered package has the hash of the manifest.</param>
    /// <param name="expected">The decision.</param>
    [TestCase("1.0.0", null, null, true, LauncherUpdateDecision.UpToDate)]
    [TestCase("1.0.0", null, "1.0.1", true, LauncherUpdateDecision.RejectedNotInManifest)]
    [TestCase("1.0.0", null, "1.0.0", true, LauncherUpdateDecision.RejectedNotInManifest)]
    [TestCase("1.0.1", "1.0.1", null, true, LauncherUpdateDecision.UpToDate)]
    [TestCase("1.0.2", "1.0.1", null, true, LauncherUpdateDecision.UpToDate)]
    [TestCase("1.0.1", "1.0.1", "1.0.1", true, LauncherUpdateDecision.UpToDate)]
    [TestCase("1.0.1", "1.0.1", "1.0.1", false, LauncherUpdateDecision.UpToDate)]
    [TestCase("1.0.1", "1.0.1", "1.0.2", true, LauncherUpdateDecision.UpToDate)]
    [TestCase("1.0.1.0", "1.0.1", "1.0.1", true, LauncherUpdateDecision.UpToDate)]
    [TestCase("1.0.2", "1.0.1", "1.0.1", true, LauncherUpdateDecision.UpToDate)]
    [TestCase("1.0.2", "1.0.1", "1.0.3", true, LauncherUpdateDecision.UpToDate)]
    [TestCase("1.0.1", "1.0.1-rc.1", "1.0.1-rc.1", true, LauncherUpdateDecision.UpToDate)]
    [TestCase("1.0.0", "1.0.1", null, true, LauncherUpdateDecision.RejectedVersionMismatch)]
    [TestCase("1.0.0", "1.0.1", "1.0.0", true, LauncherUpdateDecision.RejectedVersionMismatch)]
    [TestCase("1.0.0", "1.0.1", "1.0.1", true, LauncherUpdateDecision.Apply)]
    [TestCase("1.0.0.0", "1.0.1", "1.0.1", true, LauncherUpdateDecision.Apply)]
    [TestCase("1.9.0", "1.10.0", "1.10.0", true, LauncherUpdateDecision.Apply)]
    [TestCase("1.0.0", "1.0.1-rc.1", "1.0.1-rc.1", true, LauncherUpdateDecision.Apply)]
    [TestCase("1.0.0", "1.0.1", "1.0.1", false, LauncherUpdateDecision.RejectedHashMismatch)]
    [TestCase("1.0.0", "1.0.1", "1.0.2", true, LauncherUpdateDecision.RejectedVersionMismatch)]
    [TestCase("1.0.0", "1.0.1", "1.0.2", false, LauncherUpdateDecision.RejectedVersionMismatch)]
    [TestCase("1.0.0", "1.0.1", "1.0.1-rc.1", true, LauncherUpdateDecision.RejectedVersionMismatch)]
    [TestCase("1.0.0", "1.0.1", "1.0.1.0", true, LauncherUpdateDecision.RejectedVersionMismatch)]
    [TestCase("1.0.0", "1.0.1", "anything", true, LauncherUpdateDecision.RejectedVersionMismatch)]
    public void TheDecisionFollowsTheTable(
        string running, string? manifest, string? offered, bool samePackage, LauncherUpdateDecision expected)
    {
        var candidate = offered is null
            ? null
            : new LauncherUpdateCandidate(offered, Sha256Hash.Parse(samePackage ? Published : Other));

        var decision = new LauncherUpdateGate().Decide(Version.Parse(running), candidate, Manifest(manifest));

        Assert.That(decision, Is.EqualTo(expected));
    }

    private static VerifiedManifest Manifest(string? launcherVersion)
    {
        var builder = new ManifestBuilder().AddFile("Main.exe", "MZ game"u8.ToArray(), FileKind.Executable);
        if (launcherVersion is not null)
        {
            builder.WithLauncher(launcherVersion, packageSha256: Published);
        }

        return builder.BuildVerified();
    }
}
