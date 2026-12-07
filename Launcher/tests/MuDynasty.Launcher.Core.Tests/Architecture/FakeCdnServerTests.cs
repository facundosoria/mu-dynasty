// <copyright file="FakeCdnServerTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Architecture;

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks that the fake CDN behaves, and misbehaves, as it says.</summary>
[TestFixture]
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "NUnit disposes them in TearDown.")]
public class FakeCdnServerTests
{
    private const string Path = "packs/object";

    private static readonly byte[] Content = Enumerable.Range(0, 1000).Select(i => (byte)i).ToArray();

    private FakeCdnServer _server = null!;
    private HttpClient _client = null!;

    /// <summary>Starts a server with one object.</summary>
    /// <returns>The task.</returns>
    [SetUp]
    public async Task SetUpAsync()
    {
        this._server = await FakeCdnServer.StartAsync().ConfigureAwait(false);
        this._server.Add(Path, Content);
        this._client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false }) { BaseAddress = this._server.BaseUrl };
    }

    /// <summary>Stops the server.</summary>
    /// <returns>The task.</returns>
    [TearDown]
    public async Task TearDownAsync()
    {
        this._client.Dispose();
        await this._server.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>An object is served completely and the request is recorded.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ServesAnObjectAsync()
    {
        var bytes = await this._client.GetByteArrayAsync(new Uri(Path + "?x=1", UriKind.Relative)).ConfigureAwait(false);

        Assert.That(bytes, Is.EqualTo(Content));
        Assert.That(this._server.BaseUrl.Host, Is.EqualTo("127.0.0.1"));
        Assert.That(this._server.Requests, Is.EqualTo(new[] { new CdnRequest("GET", Path, "?x=1", null) }));
    }

    /// <summary>Unknown paths give 404.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UnknownPathIsNotFoundAsync()
    {
        this._server.Remove(Path);

        using var response = await this.GetAsync().ConfigureAwait(false);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    /// <summary>Ranges are respected.</summary>
    /// <param name="range">The requested range.</param>
    /// <param name="start">The first served byte.</param>
    /// <param name="length">The served length.</param>
    /// <returns>The task.</returns>
    [TestCase("bytes=100-199", 100, 100)]
    [TestCase("bytes=900-", 900, 100)]
    [TestCase("bytes=900-5000", 900, 100)]
    [TestCase("bytes=-10", 990, 10)]
    public async Task RespectsRangeAsync(string range, int start, int length)
    {
        using var response = await this.GetAsync(range).ConfigureAwait(false);
        var bytes = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.PartialContent));
        Assert.That(response.Content.Headers.ContentRange!.From, Is.EqualTo(start));
        Assert.That(bytes, Is.EqualTo(Content.Skip(start).Take(length)));
        Assert.That(this._server.Requests[0].Range, Is.EqualTo(range));
    }

    /// <summary>A range after the end is not satisfiable.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RangeAfterTheEndIsNotSatisfiableAsync()
    {
        using var response = await this.GetAsync("bytes=1000-").ConfigureAwait(false);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.RequestedRangeNotSatisfiable));
    }

    /// <summary>A folder laid out like the publisher output is served, and nothing outside of it.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ServesAFolderAsync()
    {
        using var install = new TempInstall([("dist/packs/a", [1, 2, 3]), ("secret", [4])]);
        await using var server = await FakeCdnServer.StartAsync(install.GamePath("dist")).ConfigureAwait(false);

        var bytes = await this._client.GetByteArrayAsync(server.UrlOf("packs/a")).ConfigureAwait(false);
        using var outside = await this._client.GetAsync(new Uri(server.BaseUrl + "..%2Fsecret")).ConfigureAwait(false);

        Assert.That(bytes, Is.EqualTo(new byte[] { 1, 2, 3 }));
        Assert.That(outside.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    /// <summary>The packs of a built manifest are published below packs/.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ServesBuiltPacksAsync()
    {
        var packs = new ManifestBuilder().BuildPacks();
        this._server.AddPacks(packs);

        var bytes = await this._client.GetByteArrayAsync(new Uri("packs/" + packs.Packs[0].Key, UriKind.Relative)).ConfigureAwait(false);

        Assert.That(bytes, Is.EqualTo(packs.Packs[0].Value));
    }

    /// <summary>CutAfter drops the connection in the middle of the body.</summary>
    [Test]
    public void CutAfterBreaksTheBody()
    {
        this._server.Inject(Fault.CutAfter(10), Path);

        Assert.That(
            async () => await this._client.GetByteArrayAsync(new Uri(Path, UriKind.Relative)).ConfigureAwait(false),
            Throws.InstanceOf<HttpRequestException>().Or.InstanceOf<IOException>());
    }

    /// <summary>The bytes before a cut arrive.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task CutAfterDeliversTheFirstBytesAsync()
    {
        this._server.Inject(Fault.CutAfter(10), Path);

        using var response = await this._client.GetAsync(new Uri(Path, UriKind.Relative), HttpCompletionOption.ResponseHeadersRead)
            .ConfigureAwait(false);
        var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
        var buffer = new byte[10];
        await stream.ReadExactlyAsync(buffer).ConfigureAwait(false);

        Assert.That(buffer, Is.EqualTo(Content.Take(10)));
        Assert.That(response.Content.Headers.ContentLength, Is.EqualTo(Content.Length));
    }

    /// <summary>A status fault applies the given number of times.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StatusAppliesSeveralTimesAsync()
    {
        this._server.Inject(Fault.Status(503, times: 2));
        var codes = new List<int>();
        for (var i = 0; i < 3; i++)
        {
            using var response = await this.GetAsync().ConfigureAwait(false);
            codes.Add((int)response.StatusCode);
        }

        Assert.That(codes, Is.EqualTo(new[] { 503, 503, 200 }));
    }

    /// <summary>IgnoreRange answers 200 with everything.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task IgnoreRangeSendsEverythingAsync()
    {
        this._server.Inject(Fault.IgnoreRange(), Path);

        using var response = await this.GetAsync("bytes=100-199").ConfigureAwait(false);
        var bytes = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(bytes, Is.EqualTo(Content));
    }

    /// <summary>CorruptByte changes one byte of the resource, also inside a range.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task CorruptByteChangesOneByteAsync()
    {
        this._server.Inject(Fault.CorruptByte(105), Path);

        using var response = await this.GetAsync("bytes=100-109").ConfigureAwait(false);
        var bytes = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);

        var changed = Enumerable.Range(0, 10).Where(i => bytes[i] != Content[100 + i]);
        Assert.That(changed, Is.EqualTo(new[] { 5 }));

        this._server.ClearFaults();
        Assert.That(await this._client.GetByteArrayAsync(new Uri(Path, UriKind.Relative)).ConfigureAwait(false), Is.EqualTo(Content));
    }

    /// <summary>Throttle slows the body down.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ThrottleSlowsDownAsync()
    {
        this._server.Inject(Fault.Throttle(2000), Path);
        var watch = Stopwatch.StartNew();

        var bytes = await this._client.GetByteArrayAsync(new Uri(Path, UriKind.Relative)).ConfigureAwait(false);

        // 1000 bytes at 2000 bytes per second take half a second; the margin covers timer resolution.
        Assert.That(watch.Elapsed, Is.GreaterThan(TimeSpan.FromMilliseconds(400)));
        Assert.That(bytes, Is.EqualTo(Content));
    }

    /// <summary>Delay waits before answering.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DelayWaitsAsync()
    {
        this._server.Inject(Fault.Delay(TimeSpan.FromMilliseconds(300)), Path);
        var watch = Stopwatch.StartNew();

        using var response = await this.GetAsync().ConfigureAwait(false);

        Assert.That(watch.Elapsed, Is.GreaterThan(TimeSpan.FromMilliseconds(250)));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    /// <summary>Hang never answers.</summary>
    [Test]
    public void HangNeverAnswers()
    {
        this._server.Inject(Fault.Hang(), Path);
        using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        Assert.That(
            async () => await this._client.GetAsync(new Uri(Path, UriKind.Relative), timeout.Token).ConfigureAwait(false),
            Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>Disposing releases a hanging request.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DisposeEndsHangingRequestsAsync()
    {
        this._server.Inject(Fault.Hang(), Path);
        var request = this._client.GetAsync(new Uri(Path, UriKind.Relative));
        while (this._server.Requests.Count == 0)
        {
            await Task.Delay(10).ConfigureAwait(false);
        }

        await this._server.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false);

#pragma warning disable VSTHRD003 // The request was started above on purpose, to be pending while the server stops.
        Assert.That(async () => await request.ConfigureAwait(false), Throws.InstanceOf<HttpRequestException>());
#pragma warning restore VSTHRD003
    }

    /// <summary>A path fault leaves other paths alone.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FaultsArePerPathAsync()
    {
        this._server.Inject(Fault.Status(500), "other");

        using var response = await this.GetAsync().ConfigureAwait(false);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    /// <summary>Redirections and custom handlers answer a path.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RedirectsAndHandlesAsync()
    {
        this._server.Redirect("moved", this._server.UrlOf(Path));

        using var response = await this._client.GetAsync(new Uri("moved", UriKind.Relative)).ConfigureAwait(false);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(response.Headers.Location, Is.EqualTo(this._server.UrlOf(Path)));
    }

    private async Task<HttpResponseMessage> GetAsync(string? range = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(Path, UriKind.Relative));
        if (range is not null)
        {
            request.Headers.Range = RangeHeaderValue.Parse(range);
        }

        return await this._client.SendAsync(request).ConfigureAwait(false);
    }
}
