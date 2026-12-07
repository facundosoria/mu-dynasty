// <copyright file="VerifyAndDeployTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Commands;

using System.Text.Json.Nodes;
using MuDynasty.Launcher.Publisher.Tests.Support;
using MuDynasty.Launcher.TestKit;

/// <summary><c>verify</c> and <c>deploy</c>.</summary>
[TestFixture]
public class VerifyAndDeployTests : PublisherTestBase
{
    private string Manifest => Path.Combine(this.Fixture.Store, "manifests", "stable.json");

    /// <summary>Publishes a version to check.</summary>
    [SetUp]
    public void PublishVersion()
    {
        Assert.That(this.Fixture.PublishKeys(), Is.Zero);
        this.Fixture.Publish();
    }

    /// <summary>A good envelope verifies, taking the keys next to it.</summary>
    [Test]
    public void GoodEnvelopeVerifies()
    {
        Assert.That(this.Fixture.Run("verify", "--envelope", this.Manifest), Is.Zero, this.Fixture.Console.Text);
        Assert.That(this.Fixture.Console.Text, Does.Contain("Valid: stable 1.0.0, sequence 1"));
    }

    /// <summary>A changed payload fails.</summary>
    [Test]
    public void AlteredEnvelopeFails()
    {
        var envelope = JsonNode.Parse(File.ReadAllBytes(this.Manifest))!;
        var payload = Convert.FromBase64String(envelope["payload"]!.GetValue<string>());
        payload[^10] ^= 1;
        envelope["payload"] = Convert.ToBase64String(payload);
        File.WriteAllText(this.Manifest, envelope.ToJsonString());

        Assert.That(this.Fixture.Run("verify", "--envelope", this.Manifest), Is.EqualTo(4));
    }

    /// <summary>The wrong channel fails, and a missing file is a store error.</summary>
    [Test]
    public void WrongChannelAndMissingFileFail()
    {
        Assert.That(this.Fixture.Run("verify", "--envelope", this.Manifest, "--channel", "test"), Is.EqualTo(4));
        Assert.That(this.Fixture.Run("verify", "--envelope", this.Manifest + ".missing"), Is.EqualTo(3));
    }

    /// <summary>A served manifest verifies over its address.</summary>
    [Test]
    public async Task ServedEnvelopeVerifiesAsync()
    {
        await using var cdn = await FakeCdnServer.StartAsync(this.Fixture.Store).ConfigureAwait(false);

        var code = await Task.Run(() => this.Fixture.Run("verify", "--envelope", cdn.UrlOf("manifests/stable.json").AbsoluteUri)).ConfigureAwait(false);

        Assert.That(code, Is.Zero, this.Fixture.Console.Text);
        Assert.That(cdn.Requests.Select(request => request.Path), Has.Some.EndsWith("manifests/keys.json"));
    }

    /// <summary>Deploy runs wrangler inside the checked folder.</summary>
    [Test]
    public void DeployRunsWrangler()
    {
        var code = this.Fixture.Run("deploy", "--store", this.Fixture.Store, "--project", "mu-dynasty", "--wrangler", "wrangler-fake");

        Assert.That(code, Is.Zero, this.Fixture.Console.Text);
        var call = this.Fixture.Processes.Calls[^1];
        Assert.That(call.File, Is.EqualTo("wrangler-fake"));
        Assert.That(call.Arguments, Is.EqualTo(new[] { "pages", "deploy", ".", "--project-name", "mu-dynasty", "--branch", "main" }));
        Assert.That(call.Folder, Is.EqualTo(this.Fixture.Store));
    }

    /// <summary>A failing wrangler is a store error.</summary>
    [Test]
    public void FailedDeploymentIsReported()
    {
        this.Fixture.Processes.ExitCode = 1;

        Assert.That(this.Fixture.Run("deploy", "--store", this.Fixture.Store, "--project", "mu-dynasty"), Is.EqualTo(3));
    }

    /// <summary>A broken folder is not uploaded.</summary>
    /// <param name="damage">What is wrong.</param>
    [TestCase("damaged pack")]
    [TestCase("missing pack")]
    [TestCase("no keys")]
    [TestCase("half written file")]
    public void BrokenFolderIsNotDeployed(string damage)
    {
        var pack = Path.Combine(this.Fixture.Store, "packs", this.Fixture.Packs().Single());
        switch (damage)
        {
            case "damaged pack":
                File.AppendAllText(pack, "x");
                break;
            case "missing pack":
                File.Delete(pack);
                break;
            case "no keys":
                File.Delete(Path.Combine(this.Fixture.Store, "manifests", "keys.json"));
                break;
            default:
                File.WriteAllText(pack + ".tmp", "x");
                break;
        }

        var calls = this.Fixture.Processes.Calls.Count;
        Assert.That(this.Fixture.Run("deploy", "--store", this.Fixture.Store, "--project", "mu-dynasty"), Is.EqualTo(3));
        Assert.That(this.Fixture.Processes.Calls, Has.Count.EqualTo(calls));
    }

    /// <summary>
    /// Pages would run or apply some files, so anything outside the layout of the site stops the deployment.
    /// </summary>
    /// <param name="path">The file which appeared in the folder.</param>
    [TestCase("_worker.js")]
    [TestCase("_redirects")]
    [TestCase("_routes.json")]
    [TestCase("functions/x.js")]
    [TestCase("wrangler.toml")]
    [TestCase(".wrangler/deploy/config.json")]
    [TestCase("index.html")]
    [TestCase("packs/_worker.js")]
    [TestCase("manifests/other.json")]
    [TestCase("manifests/stable/007.json")]
    [TestCase("manifests/stable/_headers")]
    public void ForeignFileIsNotDeployed(string path)
    {
        var full = Path.Combine(this.Fixture.Store, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, "x");
        var calls = this.Fixture.Processes.Calls.Count;

        var code = this.Fixture.Run("deploy", "--store", this.Fixture.Store, "--project", "mu-dynasty");

        Assert.That(code, Is.EqualTo(3));
        Assert.That(this.Fixture.Console.Text, Does.Contain("not part of the site").And.Contain(path));
        Assert.That(this.Fixture.Processes.Calls, Has.Count.EqualTo(calls));
    }

    /// <summary>Changed cache rules or a changed page of missing files are not deployed.</summary>
    /// <param name="path">The changed file.</param>
    [TestCase("_headers")]
    [TestCase("404.html")]
    public void ChangedStaticFileIsNotDeployed(string path)
    {
        File.AppendAllText(Path.Combine(this.Fixture.Store, path), "/*\r\n  Access-Control-Allow-Origin: *\r\n");

        Assert.That(this.Fixture.Run("deploy", "--store", this.Fixture.Store, "--project", "mu-dynasty"), Is.EqualTo(3));
        Assert.That(this.Fixture.Console.Text, Does.Contain(path + " is not what the publisher writes"));
    }

    /// <summary>The cache of wrangler, which it never uploads, does not stop the next deployment.</summary>
    [Test]
    public void WranglerCacheIsIgnoredWithAWarning()
    {
        foreach (var path in new[] { ".wrangler/cache/pages.json", "node_modules/.cache/wrangler/pages.json" })
        {
            var full = Path.Combine(this.Fixture.Store, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, "{}");
        }

        var code = this.Fixture.Run("deploy", "--store", this.Fixture.Store, "--project", "mu-dynasty");

        Assert.That(code, Is.Zero, this.Fixture.Console.Text);
        Assert.That(this.Fixture.Console.Text, Does.Contain("ignored, wrangler does not upload it: .wrangler/cache/pages.json"));
    }

    /// <summary>A project name which a batch file could read as a command is refused.</summary>
    [Test]
    public void StrangeProjectNameIsRefused()
        => Assert.That(this.Fixture.Run("deploy", "--store", this.Fixture.Store, "--project", "x&calc"), Is.EqualTo(1));
}
