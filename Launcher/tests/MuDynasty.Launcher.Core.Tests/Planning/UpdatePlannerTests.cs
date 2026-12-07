// <copyright file="UpdatePlannerTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Planning;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Planning;
using MuDynasty.Launcher.Core.Scanning;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks the plans.</summary>
[TestFixture]
public class UpdatePlannerTests
{
    /// <summary>Plans for typical situations. Each file of the target has a state: 'o' ok, 'm' modified, '-' missing.</summary>
    /// <param name="states">The states of exe, a and b.</param>
    /// <param name="indexed">The paths of the index, or nothing without an index.</param>
    /// <param name="fetch">The expected files to fetch.</param>
    /// <param name="delete">The expected files to delete.</param>
    /// <param name="repaired">The expected number of repairs.</param>
    [TestCase("---", null, "a,b,Main.exe", "", 0, TestName = "EmptyInstallation")]
    [TestCase("ooo", "Main.exe,a,b", "", "", 0, TestName = "NothingChanged")]
    [TestCase("omo", "Main.exe,a,b", "a", "", 1, TestName = "OneChange")]
    [TestCase("ooo", "Main.exe,a,b,old", "", "old", 0, TestName = "OneDeletion")]
    [TestCase("m-o", "main.EXE,b,z/old,old", "a,Main.exe", "old,z/old", 1, TestName = "Mixture")]
    [TestCase("ooo", null, "", "", 0, TestName = "CompleteWithoutAnIndex")]
    [TestCase("-mo", "Main.exe,a,b", "a,Main.exe", "", 2, TestName = "OneDeletedAndOneEditedFile")]
    [TestCase("--o", "main.exe,b", "a,Main.exe", "", 1, TestName = "AMissingFileCountsOnlyWhenItWasInstalled")]
    [TestCase("---", null, "a,b,Main.exe", "", 0, TestName = "NothingIsRepairedWithoutAnIndex")]
    public void CreatesThePlan(string states, string? indexed, string fetch, string delete, int repaired)
    {
        var target = Manifest();
        var scan = Scan(target, states);
        var index = indexed is null ? null : Index(indexed.Split(','));

        var plan = new UpdatePlanner().CreatePlan(target, index, scan);

        Assert.Multiple(() =>
        {
            Assert.That(plan.Target, Is.SameAs(target));
            Assert.That(string.Join(',', plan.ToFetch.Select(file => file.Path.Value)), Is.EqualTo(fetch));
            Assert.That(string.Join(',', plan.ToDelete.Select(path => path.Value)), Is.EqualTo(delete));
            Assert.That(plan.RepairedCount, Is.EqualTo(repaired));
            Assert.That(plan.Unchanged, Is.EqualTo(scan.Observed));
            Assert.That(plan.FetchFinalBytes, Is.EqualTo(plan.ToFetch.Sum(file => file.Size)));
            Assert.That(plan.FetchPackedBytes, Is.EqualTo(plan.ToFetch.Sum(file => file.Object.PackedSize)));
            Assert.That(plan.IsEmpty, Is.EqualTo(fetch.Length == 0 && delete.Length == 0));
        });
    }

    /// <summary>Content which is stored once is downloaded once but written twice.</summary>
    [Test]
    public void SharedContentIsDownloadedOnce()
    {
        var target = new ManifestBuilder().ClearFiles()
            .AddFile("Main.exe", "MZ"u8.ToArray(), FileKind.Executable)
            .AddFile("a", "same"u8.ToArray())
            .AddFile("b", "same"u8.ToArray())
            .BuildVerified();

        var plan = new UpdatePlanner().CreatePlan(target, null, Scan(target, "---"));

        Assert.That(plan.FetchPackedBytes, Is.EqualTo(6));
        Assert.That(plan.FetchFinalBytes, Is.EqualTo(10));
    }

    private static VerifiedManifest Manifest() => new ManifestBuilder().ClearFiles()
        .AddFile("Main.exe", "MZ"u8.ToArray(), FileKind.Executable)
        .AddFile("a", "content a"u8.ToArray())
        .AddFile("b", "content bb"u8.ToArray())
        .BuildVerified();

    private static ScanReport Scan(VerifiedManifest target, string states)
    {
        var findings = target.Manifest.Files
            .Select((file, position) => new FileFinding(file, states[position] switch
            {
                'o' => FileState.Ok,
                'm' => FileState.Modified,
                _ => FileState.Missing,
            }))
            .ToList();
        var observed = findings
            .Where(finding => finding.State == FileState.Ok)
            .ToDictionary(finding => finding.File.Path, finding => new LocalFileRecord(finding.File.Size, default, finding.File.Sha256));
        return new ScanReport(ScanMode.Quick, findings, observed);
    }

    private static LocalIndex Index(string[] paths) => new(
        1,
        "0.9.0",
        default,
        paths.ToDictionary(ManifestPath.Create, _ => new LocalFileRecord(1, default, default)));
}
