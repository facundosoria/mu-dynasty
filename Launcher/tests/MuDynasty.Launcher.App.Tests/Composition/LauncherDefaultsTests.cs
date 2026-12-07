// <copyright file="LauncherDefaultsTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Composition;

using MuDynasty.Launcher.App.Composition;

/// <summary>The addresses which are built into the launcher.</summary>
[TestFixture]
public class LauncherDefaultsTests
{
    private const string Site = LauncherDefaults.SiteHost;

    /// <summary>The web link is the site, and there is no Discord link until an invitation exists.</summary>
    [Test]
    public void TheLinksOfTheWindowAreConfigured()
        => Assert.Multiple(() =>
        {
            Assert.That(LauncherDefaults.Links.Web, Is.EqualTo(new Uri($"https://{Site}/")));
            Assert.That(LauncherDefaults.Links.Discord, Is.Null);
        });

    /// <summary>Without web mirrors the site is the only source, and the game server is asked for its state.</summary>
    [Test]
    public void WithoutWebMirrorsOnlyTheSiteIsAsked()
        => Assert.Multiple(() =>
        {
            Assert.That(
                LauncherDefaults.Endpoints.ManifestUrls.Select(url => url.OriginalString),
                Is.EqualTo(new[] { $"https://{Site}/manifests/{{channel}}.json" }));
            Assert.That(
                LauncherDefaults.KeysUrls.Select(url => url.OriginalString),
                Is.EqualTo(new[] { $"https://{Site}/manifests/keys.json" }));
            Assert.That(LauncherDefaults.Endpoints.ServerStatusUrl, Is.Null);
            Assert.That(LauncherDefaults.Endpoints.AllowedHosts, Is.EquivalentTo(new[] { Site, "github.com" }));
            Assert.That(LauncherDefaults.Endpoints.AllowLoopbackHttp, Is.False);
        });

    /// <summary>A web mirror comes after the site, is allowed and gives the state of the server.</summary>
    [Test]
    public void AWebMirrorComesAfterTheSite()
    {
        var endpoints = LauncherDefaults.EndpointsFor(["web.example.invalid", "other.example.invalid"]);

        Assert.Multiple(() =>
        {
            Assert.That(
                endpoints.ManifestUrls.Select(url => url.OriginalString),
                Is.EqualTo(new[]
                {
                    $"https://{Site}/manifests/{{channel}}.json",
                    "https://web.example.invalid/api/client/manifest?channel={channel}",
                    "https://other.example.invalid/api/client/manifest?channel={channel}",
                }));
            Assert.That(
                LauncherDefaults.KeysUrlsFor(["web.example.invalid"]).Select(url => url.OriginalString),
                Is.EqualTo(new[]
                {
                    $"https://{Site}/manifests/keys.json",
                    "https://web.example.invalid/api/client/keys",
                }));
            Assert.That(endpoints.ServerStatusUrl, Is.EqualTo(new Uri("https://web.example.invalid/api/server/status")));
            Assert.That(
                endpoints.AllowedHosts,
                Is.EquivalentTo(new[] { Site, "github.com", "web.example.invalid", "other.example.invalid" }));
        });
    }

    /// <summary>The account of the launcher releases is a name of GitHub.</summary>
    /// <param name="owner">The text.</param>
    [TestCase("a")]
    [TestCase("mu-dynasty")]
    [TestCase("Player2026")]
    [TestCase("abcdefghij-abcdefghij-abcdefghij-abcdef")]
    public void AnAccountNameIsAccepted(string owner)
        => Assert.That(LauncherDefaults.IsReleasesOwner(owner), Is.True);

    /// <summary>The placeholder and anything which cannot be an account are refused.</summary>
    /// <param name="owner">The text.</param>
    [TestCase(LauncherDefaults.ReleasesOwnerPlaceholder)]
    [TestCase("")]
    [TestCase("<cuenta>")]
    [TestCase("two words")]
    [TestCase("-leading")]
    [TestCase("trailing-")]
    [TestCase("double--dash")]
    [TestCase("owner/repository")]
    [TestCase("https://github.com/owner")]
    [TestCase("owner\n")]
    [TestCase("abcdefghij-abcdefghij-abcdefghij-abcdefg")]
    public void AnythingElseIsNotAnAccount(string owner)
        => Assert.That(LauncherDefaults.IsReleasesOwner(owner), Is.False);

    /// <summary>The source holds the placeholder or a real account, never something half filled in.</summary>
    [Test]
    public void TheBuiltInAccountIsThePlaceholderOrAnAccount()
        => Assert.That(
            LauncherDefaults.ReleasesOwner == LauncherDefaults.ReleasesOwnerPlaceholder
                || LauncherDefaults.IsReleasesOwner(LauncherDefaults.ReleasesOwner),
            Is.True);

    /// <summary>Only secure addresses of the listed hosts may be opened.</summary>
    /// <param name="address">The address.</param>
    [TestCase("http://" + Site + "/")]
    [TestCase("https://other.pages.dev/")]
    [TestCase("https://preview." + Site + "/")]
    [TestCase("https://" + Site + ".attacker.invalid/")]
    [TestCase("https://user@" + Site + "/")]
    [TestCase("https://discord.gg/invite")]
    [TestCase("file:///C:/Windows/System32/calc.exe")]
    public void OtherAddressesAreNotOpened(string address)
        => Assert.That(LauncherDefaults.Allowed(new Uri(address)), Is.Null);
}
