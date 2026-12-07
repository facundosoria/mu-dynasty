// <copyright file="BuildGateTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Gate;

using MuDynasty.Launcher.Publisher.Gate;
using MuDynasty.Launcher.Publisher.Tests.Support;

/// <summary>The publication gate and the control socket barrier.</summary>
[TestFixture]
public class BuildGateTests : PublisherTestBase
{
    /// <summary>Only a clean player build in Release passes.</summary>
    /// <param name="preset">The preset.</param>
    /// <param name="configuration">The configuration.</param>
    /// <param name="dirty">Whether the tree was dirty.</param>
    [TestCase("windows-x64-mueditor", "Release", false)]
    [TestCase("windows-x64", "Debug", false)]
    [TestCase("windows-x64", "Release", true)]
    public void DevelopmentBuildIsRefused(string preset, string configuration, bool dirty)
    {
        this.Fixture.PublishKeys();
        this.Fixture.WriteBuildInfo(preset, configuration, dirty);

        Assert.That(this.Fixture.Run([.. this.Fixture.PublishArguments()]), Is.EqualTo(2), this.Fixture.Console.Text);
        Assert.That(this.Fixture.Console.Prompts, Has.None.Contains("'test-pub-stable'"));
        Assert.That(Directory.Exists(Path.Combine(this.Fixture.Store, "packs")), Is.False);
    }

    /// <summary>A commit without the release tag is refused.</summary>
    [Test]
    public void MissingTagIsRefused()
    {
        this.Fixture.PublishKeys();
        var arguments = this.Fixture.PublishArguments("2.0.0");
        this.Fixture.Processes.Tags.Clear();
        this.Fixture.Processes.Tags.Add("client-v1.0.0");

        Assert.That(this.Fixture.Run([.. arguments]), Is.EqualTo(2));
        Assert.That(this.Fixture.Console.Text, Does.Contain("client-v2.0.0"));
        Assert.That(this.Fixture.Processes.Calls[^1].Arguments, Does.Contain("--points-at").And.Contain("cb677fe510"));
    }

    /// <summary>A folder without <c>build.json</c> is refused.</summary>
    [Test]
    public void MissingBuildInfoIsRefused()
    {
        File.Delete(Path.Combine(this.Fixture.Source, "build.json"));

        Assert.That(this.Fixture.Run([.. this.Fixture.PublishArguments()]), Is.EqualTo(2));
    }

    /// <summary>A development build may go to the test channel when it is asked for.</summary>
    [Test]
    public void TestBuildIsAllowedOnTheTestChannel()
    {
        this.Fixture.PublishKeys();
        this.Fixture.WriteBuildInfo("windows-x64-mueditor", "Release", dirty: true);

        var manifest = this.Fixture.Publish("1.0.0", "test", "--allow-test-build");

        Assert.That(manifest.Sequence, Is.EqualTo(1));
        Assert.That(this.Fixture.Console.Text, Does.Contain("Test build allowed"));
    }

    /// <summary>The same permission does not exist for the stable channel, even for a good build.</summary>
    [Test]
    public void TestBuildPermissionIsRefusedOnStable()
    {
        this.Fixture.PublishKeys();

        Assert.That(this.Fixture.Run([.. this.Fixture.PublishArguments(), "--allow-test-build"]), Is.EqualTo(2));
    }

    /// <summary>A client with the control socket is never published, in no channel.</summary>
    /// <param name="wide">Whether the text is UTF-16.</param>
    /// <param name="file">The program which holds it.</param>
    [TestCase(false, "Main.exe")]
    [TestCase(true, "Main.exe")]
    [TestCase(false, "MUnique.Client.Library.dll")]
    public void ControlSocketIsRefusedAlways(bool wide, string file)
    {
        this.Fixture.PublishKeys();
        var encoding = wide ? Encoding.Unicode : Encoding.ASCII;
        this.Fixture.AddFile(file, [.. "MZ.."u8.ToArray(), .. encoding.GetBytes("MU_CONTROL_SOCKET"), 0, 0]);

        var code = this.Fixture.Run([.. this.Fixture.PublishArguments("1.0.0", "test"), "--allow-test-build"]);

        Assert.That(code, Is.EqualTo(2));
        Assert.That(this.Fixture.Console.Text, Does.Contain("control socket"));
        Assert.That(File.Exists(Path.Combine(this.Fixture.Store, "manifests", "test.json")), Is.False);
    }

    /// <summary>The marker is the environment variable of the client, not a similar text.</summary>
    [Test]
    public void ScannerOnlyMatchesTheMarker()
    {
        Assert.That(ControlSocketScanner.Contains("MU_CONTROL_SOCKE MU_CONFIG_PATH"u8), Is.False);
        Assert.That(ControlSocketScanner.Contains("xxMU_CONTROL_SOCKETxx"u8), Is.True);
    }
}
