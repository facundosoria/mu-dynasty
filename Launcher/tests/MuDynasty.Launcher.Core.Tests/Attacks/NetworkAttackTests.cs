// <copyright file="NetworkAttackTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Attacks;

using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Tests.Transfer;
using MuDynasty.Launcher.Core.Transfer;
using MuDynasty.Launcher.TestKit;

/// <summary>A6 and A24: hosts outside the list, redirections and endless answers.</summary>
[TestFixture]
[Category("Attack")]
public class NetworkAttackTests
{
    // The server stops here; a launcher without a limit would have read all of it.
    private const long EndlessBytes = 256L * 1024 * 1024;

    /// <summary>A6: a signed manifest cannot point the downloads at a host of the attacker.</summary>
    /// <param name="url">The base URL.</param>
    /// <returns>The task.</returns>
    [TestCaseSource(nameof(HostileUrls))]
    public Task A6ABaseUrlOnAnotherHostRefusesTheManifestAsync(string url)
    {
        var builder = new ManifestBuilder();
        builder.BaseUrls.Clear();
        builder.BaseUrls.Add(url);
        return AssertRefusedAsync(builder);
    }

    /// <summary>A6: neither can the feed of the launcher updates.</summary>
    /// <param name="url">The feed.</param>
    /// <returns>The task.</returns>
    [TestCaseSource(nameof(HostileUrls))]
    public Task A6ALauncherFeedOnAnotherHostRefusesTheManifestAsync(string url)
    {
        var builder = new ManifestBuilder().WithLauncher(feed: url);
        builder.BaseUrls.Clear();
        builder.BaseUrls.Add("https://cdn.allowed.invalid/packs/");
        return AssertRefusedAsync(builder);
    }

    /// <summary>A6: a redirection to another host is not followed for the keys, the manifest or a pack.</summary>
    /// <param name="target">Where the server sends the launcher.</param>
    /// <returns>The task.</returns>
    [TestCase("https://evil.invalid/x")]
    [TestCase("http://evil.invalid/x")]
    [TestCase("http://cdn.allowed.invalid/x")]
    [TestCase("https://user@cdn.allowed.invalid/x")]
    [TestCase("ftp://cdn.allowed.invalid/x")]
    public async Task A6ARedirectionOutOfTheListIsNeverRequestedAsync(string target)
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        var builder = engine.NewManifest().AddFile("Main.exe", "MZ"u8.ToArray(), FileKind.Executable);
        var manifest = engine.Publish(builder);
        var pack = "packs/" + manifest.Manifest.Packs[0].Sha256;
        foreach (var path in new[] { "manifests/keys.json", "web/keys.json", pack })
        {
            engine.Cdn.Redirect(path, new Uri(target));
        }

        using var recorder = new HostRecorder(LauncherHttp.CreateHandler(engine.Transfer));
        using var client = new HttpClient(recorder);

        Assert.ThrowsAsync<ManifestUnavailableException>(
            async () => await engine.Provider(client: client).GetLatestAsync(CancellationToken.None).ConfigureAwait(false));
        var plan = await engine.PlanAsync(manifest).ConfigureAwait(false);
        Assert.ThrowsAsync<ObjectUnavailableException>(async () => await new UpdateDownloader(
            client,
            engine.Options(),
            engine.Layout,
            new TokenBucketBandwidthLimiter(TimeProvider.System),
            new FileHasher(),
            new DiskSpaceProbe(),
            TimeProvider.System,
            NullLogger<UpdateDownloader>.Instance,
            (_, _) => Task.CompletedTask).DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false));

        Assert.That(recorder.Requested.Select(url => url.Host).Distinct(), Is.EqualTo(new[] { "127.0.0.1" }));
    }

    /// <summary>A24: a chain of redirections stops after three.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A24AChainOfRedirectionsStopsAfterThreeAsync()
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        for (var step = 0; step < 20; step++)
        {
            engine.Cdn.Redirect(step == 0 ? "manifests/keys.json" : $"hop{step}", engine.Cdn.UrlOf($"hop{step + 1}"));
        }

        engine.Cdn.Add("hop20", new KeysBuilder().BuildEnvelope());

        Assert.ThrowsAsync<ManifestUnavailableException>(
            async () => await engine.Provider().GetLatestAsync(CancellationToken.None).ConfigureAwait(false));

        Assert.That(
            engine.Cdn.Requests.Select(request => request.Path).Where(path => path.StartsWith("hop", StringComparison.Ordinal)),
            Is.EqualTo(new[] { "hop1", "hop2", "hop3" }));
    }

    /// <summary>A24: a redirection to itself ends.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A24ARedirectionLoopEndsAsync()
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        engine.Cdn.Redirect("manifests/keys.json", engine.Cdn.UrlOf("manifests/keys.json"));

        Assert.ThrowsAsync<ManifestUnavailableException>(
            async () => await engine.Provider().GetLatestAsync(CancellationToken.None).ConfigureAwait(false));

        Assert.That(engine.Cdn.Requests.Count(request => request.Path == "manifests/keys.json"), Is.LessThanOrEqualTo(4));
    }

    /// <summary>A15 and A24: an endless keys document is cut off at its limit.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A24AnEndlessKeysDocumentIsCutOffAsync()
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        Endless(engine.Cdn, "manifests/keys.json", "web/keys.json");
        using var recorder = new HostRecorder(LauncherHttp.CreateHandler(engine.Transfer));
        using var client = new HttpClient(recorder);

        Assert.ThrowsAsync<ManifestUnavailableException>(
            async () => await engine.Provider(client: client).GetLatestAsync(CancellationToken.None).ConfigureAwait(false));

        Assert.That(recorder.BytesRead, Is.LessThanOrEqualTo(2 * (new LauncherLimits().MaxKeysBytes + 1)));
        Assert.That(File.Exists(engine.Layout.KeysCachePath), Is.False);
    }

    /// <summary>A15 and A24: an endless manifest is cut off at its limit.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A24AnEndlessManifestIsCutOffAsync()
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        engine.Cdn.Add("manifests/keys.json", new KeysBuilder().BuildEnvelope());
        Endless(engine.Cdn, "manifests/stable.json", "web/stable.json");
        using var recorder = new HostRecorder(LauncherHttp.CreateHandler(engine.Transfer));
        using var client = new HttpClient(recorder);

        var exception = Assert.ThrowsAsync<ManifestUnavailableException>(
            async () => await engine.Provider(client: client).GetLatestAsync(CancellationToken.None).ConfigureAwait(false));

        Assert.Multiple(() =>
        {
            Assert.That(
                exception!.Attempts.Select(attempt => (attempt.Error as ManifestRejectedException)?.Reason),
                Is.All.EqualTo(ManifestRejectionReason.EnvelopeTooLarge));
            var keys = new KeysBuilder().BuildEnvelope().Length;
            Assert.That(recorder.BytesRead, Is.LessThanOrEqualTo(keys + (2 * (new LauncherLimits().MaxEnvelopeBytes + 1))));
        });
    }

    /// <summary>A24: an endless answer about the server is cut off and ignored.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A24AnEndlessServerStatusIsIgnoredAsync()
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        Endless(engine.Cdn, "api/server/status");
        using var recorder = new HostRecorder(LauncherHttp.CreateHandler(engine.Transfer));
        using var client = new HttpClient(recorder);
        var options = engine.Options();
        options = options with { Endpoints = options.Endpoints with { ServerStatusUrl = engine.Cdn.UrlOf("api/server/status") } };
        var probe = new ServerStatusProbe(
            client, options, NullLogger<ServerStatusProbe>.Instance, TimeSpan.FromSeconds(5));

        var status = await probe.GetAsync(new ServerEndpoint("server.invalid", 44405), CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status.Availability, Is.EqualTo(ServerAvailability.Unknown));
            Assert.That(recorder.BytesRead, Is.LessThanOrEqualTo(new LauncherLimits().MaxStatusBytes + 1));
        });
    }

    /// <summary>A24: a server status which redirects to another host is not followed.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A24AServerStatusRedirectionIsNotFollowedAsync()
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        engine.Cdn.Redirect("api/server/status", new Uri("https://evil.invalid/status"));
        var options = engine.Options();
        options = options with { Endpoints = options.Endpoints with { ServerStatusUrl = engine.Cdn.UrlOf("api/server/status") } };
        using var recorder = new HostRecorder(LauncherHttp.CreateHandler(engine.Transfer));
        using var client = new HttpClient(recorder);
        var probe = new ServerStatusProbe(client, options, NullLogger<ServerStatusProbe>.Instance, TimeSpan.FromSeconds(2));

        var status = await probe.GetAsync(new ServerEndpoint("server.invalid", 44405), CancellationToken.None).ConfigureAwait(false);

        Assert.That(status.Availability, Is.EqualTo(ServerAvailability.Unknown));
        Assert.That(recorder.Requested.Select(url => url.Host), Is.EqualTo(new[] { "127.0.0.1" }));
    }

    private static async Task AssertRefusedAsync(ManifestBuilder builder)
    {
        await using var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        engine.Cdn.Add("manifests/keys.json", new KeysBuilder().BuildEnvelope());
        engine.Cdn.Add("manifests/stable.json", builder.BuildEnvelope());

        var exception = Assert.ThrowsAsync<ManifestUnavailableException>(
            async () => await engine.Provider().GetLatestAsync(CancellationToken.None).ConfigureAwait(false));

        Assert.That(
            exception!.Attempts.Select(attempt => (attempt.Error as ManifestRejectedException)?.Reason),
            Has.Some.EqualTo(ManifestRejectionReason.InvalidUrl));
    }

    // Answers without end, until the launcher hangs up.
    private static void Endless(FakeCdnServer cdn, params string[] paths)
    {
        foreach (var path in paths)
        {
            cdn.Handle(path, async context =>
            {
                var block = new byte[64 * 1024];
                try
                {
                    for (long written = 0; written < EndlessBytes; written += block.Length)
                    {
                        await context.Response.Body.WriteAsync(block, context.RequestAborted).ConfigureAwait(false);
                    }
                }
                catch (Exception exception) when (exception is OperationCanceledException or IOException)
                {
                    // The launcher hung up, which is the point.
                }
            });
        }
    }

    private static IEnumerable<string> HostileUrls()
    {
        yield return "https://evil.invalid/packs/";
        yield return "https://cdn.allowed.invalid.evil.invalid/packs/";
        yield return "https://evilcdn.allowed.invalid/packs/";
        yield return "https://cdn.allowed.invalid./packs/";
        yield return "http://cdn.allowed.invalid/packs/";
        yield return "http://evil.invalid/packs/";
        yield return "http://127.0.0.1.evil.invalid/packs/";
        yield return "https://127.0.0.1/packs/";
        yield return "https://cdn.allowed.invalid%2Fevil.invalid/packs/";
        yield return "https://cdn.allowed.invalid\\@evil.invalid/packs/";
        yield return "https://\u0441dn.allowed.invalid/packs/";
        yield return "file://server/share/";
    }

    /// <summary>Notes the addresses which were requested and how many bytes of their answers were read.</summary>
    private sealed class HostRecorder(HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        private long _bytesRead;

        public ConcurrentQueue<Uri> Requested { get; } = [];

        public long BytesRead => Interlocked.Read(ref this._bytesRead);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            this.Requested.Enqueue(request.RequestUri!);

            // No test goes to the network, also not when the launcher would.
            if (request.RequestUri!.Host != IPAddress.Loopback.ToString())
            {
                throw new HttpRequestException("The attack reached another host.");
            }

            var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
            var body = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            var counted = new StreamContent(new CountingStream(body, count => Interlocked.Add(ref this._bytesRead, count)));
            foreach (var header in response.Content.Headers)
            {
                counted.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            response.Content = counted;
            return response;
        }
    }

    private sealed class CountingStream(Stream inner, Action<int> read) : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var count = await inner.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
            read(count);
            return count;
        }

        public override void Flush() => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
