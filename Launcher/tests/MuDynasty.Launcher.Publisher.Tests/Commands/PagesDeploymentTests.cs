// <copyright file="PagesDeploymentTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Commands;

using MuDynasty.Launcher.Publisher.Commands;
using MuDynasty.Launcher.Publisher.Tests.Support;

/// <summary>A real deployment to Cloudflare Pages with the account of whoever runs it.</summary>
[TestFixture]
public class PagesDeploymentTests : PublisherTestBase
{
    private const string ProjectVariable = "MUD_PAGES_TEST_PROJECT";

    /// <summary>
    /// Publishes the small test version, deploys it with wrangler to the project named by the variable and
    /// audits the served site. Use a throwaway project: its content is replaced.
    /// </summary>
    [Test]
    [Explicit("Needs a Cloudflare account, 'wrangler login' and a throwaway Pages project.")]
    [Category("Online")]
    public async Task DeploysToPagesAsync()
    {
        var project = Environment.GetEnvironmentVariable(ProjectVariable);
        if (string.IsNullOrEmpty(project))
        {
            Assert.Ignore($"Set {ProjectVariable} to a throwaway Pages project.");
        }

        Assert.That(this.Fixture.PublishKeys(), Is.Zero);
        this.Fixture.Publish();
        var environment = this.Fixture.Environment with { Processes = new SystemProcessRunner() };

        var deployed = CommandLine.Run(environment, ["deploy", "--store", this.Fixture.Store, "--project", project!]);
        Assert.That(deployed, Is.Zero, this.Fixture.Console.Text);

        // Pages needs a moment until a new deployment is served everywhere.
        await Task.Delay(TimeSpan.FromSeconds(90)).ConfigureAwait(false);
        var audited = this.Fixture.Run("audit", "--site", $"https://{project}.pages.dev/", "--releases", this.Fixture.Releases);
        Assert.That(audited, Is.Zero, this.Fixture.Console.Text);
    }
}
