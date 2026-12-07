// <copyright file="ServerStatusProbeTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Launch;

using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging.Abstractions;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Transfer;
using MuDynasty.Launcher.TestKit;

/// <summary>The state of the server comes from the web, else from the game server, else it is unknown.</summary>
[TestFixture]
public class ServerStatusProbeTests
{
    private const string StatusPath = "api/server/status";

    /// <summary>The answer of the web is used.</summary>
    /// <param name="json">The answer.</param>
    /// <param name="availability">The expected state.</param>
    /// <param name="players">The expected players.</param>
    /// <returns>The task.</returns>
    [TestCase("""{ "status": "online", "playersOnline": 132 }""", ServerAvailability.Online, 132)]
    [TestCase("""{ "status": "maintenance" }""", ServerAvailability.Maintenance, null)]
    [TestCase("""{ "status": "offline", "playersOnline": -4, "more": true }""", ServerAvailability.Offline, null)]
    [TestCase("""{ "status": "online", "playersOnline": "many" }""", ServerAvailability.Online, null)]
    public async Task TakesTheAnswerOfTheWebAsync(string json, ServerAvailability availability, int? players)
    {
        await using var web = await FakeCdnServer.StartAsync().ConfigureAwait(false);
        web.Add(StatusPath, Encoding.UTF8.GetBytes(json));

        var status = await ProbeAsync(web.UrlOf(StatusPath), ClosedPort()).ConfigureAwait(false);

        Assert.That(status, Is.EqualTo(new ServerStatus(availability, players)));
    }

    /// <summary>An unusable answer of the web leads to a connection to the game server.</summary>
    /// <param name="json">The answer; <see langword="null"/> answers 503.</param>
    /// <returns>The task.</returns>
    [TestCase(null)]
    [TestCase("<html></html>")]
    [TestCase("[]")]
    [TestCase("""{ "status": "sleeping" }""")]
    [TestCase("""{ "status": 1 }""")]
    public async Task ConnectsWhenTheWebIsUnusableAsync(string? json)
    {
        await using var web = await FakeCdnServer.StartAsync().ConfigureAwait(false);
        if (json is null)
        {
            web.Inject(Fault.Status(503), StatusPath);
        }
        else
        {
            web.Add(StatusPath, Encoding.UTF8.GetBytes(json));
        }

        using var game = new TcpListener(IPAddress.Loopback, 0);
        game.Start();

        var status = await ProbeAsync(web.UrlOf(StatusPath), ((IPEndPoint)game.LocalEndpoint).Port).ConfigureAwait(false);

        Assert.That(status, Is.EqualTo(new ServerStatus(ServerAvailability.Online, null)));
    }

    /// <summary>A web which never answers, and an answer which is too large, are given up.</summary>
    /// <param name="hang">Whether the web hangs.</param>
    /// <returns>The task.</returns>
    [TestCase(true)]
    [TestCase(false)]
    public async Task GivesUpOnASlowOrHugeAnswerAsync(bool hang)
    {
        await using var web = await FakeCdnServer.StartAsync().ConfigureAwait(false);
        var padding = new string('x', 70_000);
        web.Add(StatusPath, Encoding.UTF8.GetBytes($$"""{ "status": "offline", "padding": "{{padding}}" }"""));
        if (hang)
        {
            web.Inject(Fault.Hang(), StatusPath);
        }

        using var game = new TcpListener(IPAddress.Loopback, 0);
        game.Start();

        var status = await ProbeAsync(web.UrlOf(StatusPath), ((IPEndPoint)game.LocalEndpoint).Port).ConfigureAwait(false);

        Assert.That(status.Availability, Is.EqualTo(ServerAvailability.Online));
    }

    /// <summary>A web on a host which is not allowed is never asked.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AForeignHostIsNotAskedAsync()
    {
        var status = await ProbeAsync(new Uri("https://evil.invalid/status"), ClosedPort()).ConfigureAwait(false);

        Assert.That(status, Is.EqualTo(new ServerStatus(ServerAvailability.Unknown, null)));
    }

    /// <summary>Nothing answers: unknown, without an exception, also without a web address or when cancelled.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NothingGivesUnknownAsync()
    {
        var unknown = new ServerStatus(ServerAvailability.Unknown, null);

        Assert.That(await ProbeAsync(null, ClosedPort()).ConfigureAwait(false), Is.EqualTo(unknown));
        Assert.That(await ProbeAsync(null, 80, "no-such-host.invalid").ConfigureAwait(false), Is.EqualTo(unknown));
        var cancelled = await ProbeAsync(new Uri("http://127.0.0.1:1/status"), ClosedPort(), token: new CancellationToken(true))
            .ConfigureAwait(false);
        Assert.That(cancelled, Is.EqualTo(unknown));
    }

    private static int ClosedPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static async Task<ServerStatus> ProbeAsync(Uri? web, int port, string host = "127.0.0.1", CancellationToken token = default)
    {
        var options = new LauncherCoreOptions(
            new LauncherEndpoints([], web, new HashSet<string>(), AllowLoopbackHttp: true),
            new TransferOptions(),
            new LauncherLimits(),
            ManifestChannel.Stable,
            "unused",
            0,
            new Version(0, 1, 0),
            [],
            0,
            []);
        using var client = new HttpClient(LauncherHttp.CreateHandler(options.Transfer));
        var probe = new ServerStatusProbe(client, options, NullLogger<ServerStatusProbe>.Instance, TimeSpan.FromSeconds(1));
        return await probe.GetAsync(new ServerEndpoint(host, port), token).ConfigureAwait(false);
    }
}
