// <copyright file="FullPackageTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Publishing;

using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using MuDynasty.Launcher.Publisher.Building;
using MuDynasty.Launcher.Publisher.Packaging;
using MuDynasty.Launcher.Publisher.Rules;
using MuDynasty.Launcher.Publisher.Tests.Support;
using MuDynasty.Launcher.TestKit;

/// <summary>The complete ZIP and the report.</summary>
[TestFixture]
public class FullPackageTests : PublisherTestBase
{
    /// <summary>Two runs give the same bytes.</summary>
    [Test]
    public async Task PackageIsDeterministicAsync()
    {
        var files = await ClientPreparer.PrepareAsync(this.Fixture.Source, PublishRules.Load(this.Fixture.RulesPath), CancellationToken.None).ConfigureAwait(false);
        var first = Path.Combine(this.Fixture.Root, "first.zip");
        var second = Path.Combine(this.Fixture.Root, "second.zip");

        var one = await FullPackageBuilder.BuildAsync(first, "MU Dynasty", "1.0.0", files, TestClock.Now, CancellationToken.None).ConfigureAwait(false);
        File.SetLastWriteTimeUtc(Path.Combine(this.Fixture.Source, "Main.exe"), TestClock.Now.UtcDateTime);
        var two = await FullPackageBuilder.BuildAsync(second, "MU Dynasty", "1.0.0", files, TestClock.Now, CancellationToken.None).ConfigureAwait(false);

        Assert.That(two, Is.EqualTo(one));
        Assert.That(one.Sha256.ToString(), Is.EqualTo(Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(first).ConfigureAwait(false)))));
    }

    /// <summary>The ZIP holds the published files below one folder with a note for players.</summary>
    [Test]
    public void PackageHoldsTheClientAndANote()
    {
        this.Fixture.PublishKeys();
        var zip = Path.Combine(this.Fixture.Root, "out", "full.zip");

        this.Fixture.Publish("1.0.0", "stable", "--full-package", zip);

        using var archive = ZipFile.OpenRead(zip);
        var names = archive.Entries.Select(entry => entry.FullName).ToList();
        Assert.That(names, Does.Contain("MU Dynasty/Main.exe").And.Contain("MU Dynasty/LEEME.txt"));
        Assert.That(names, Is.All.StartsWith("MU Dynasty/"));
        Assert.That(names, Has.None.EndsWith(".lib"));
        var report = JsonNode.Parse(File.ReadAllBytes(Path.Combine(this.Fixture.Root, "out", "publish-report.json")))!;
        Assert.That(report["fullPackageSize"]!.GetValue<long>(), Is.EqualTo(new FileInfo(zip).Length));
        Assert.That(report["kinds"]!["executable"]!["files"]!.GetValue<int>(), Is.EqualTo(2));
        Assert.That(report["newFiles"]!.AsArray(), Is.Not.Empty);
    }

    /// <summary>The uploaded ZIP is named in a later manifest when it holds the same files.</summary>
    [Test]
    public void UploadedPackageIsNamedInTheManifest()
    {
        this.Fixture.PublishKeys();
        var zip = Path.Combine(this.Fixture.Root, "full.zip");
        this.Fixture.Publish("1.0.0", "stable", "--full-package", zip);

        var manifest = this.Fixture.Publish(
            "1.0.0",
            "stable",
            [
                "--full-package-file",
                zip,
                "--full-package-url",
                "https://mega.invalid/file",
            ]);

        Assert.That(manifest.FullPackage!.Size, Is.EqualTo(new FileInfo(zip).Length));
        Assert.That(manifest.FullPackage.Url.AbsoluteUri, Is.EqualTo("https://mega.invalid/file"));
    }

    /// <summary>A ZIP of another version is not named.</summary>
    [Test]
    public void StalePackageIsRefused()
    {
        this.Fixture.PublishKeys();
        var zip = Path.Combine(this.Fixture.Root, "full.zip");
        this.Fixture.Publish("1.0.0", "stable", "--full-package", zip);
        this.Fixture.AddFile("Main.exe", "MZ newer");

        var code = this.Fixture.Run(
            [.. this.Fixture.PublishArguments("1.0.1"), "--full-package-file", zip, "--full-package-url", "https://mega.invalid/file"]);

        Assert.That(code, Is.EqualTo(2));
    }
}
