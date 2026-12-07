// <copyright file="UpdateDownloaderTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Transfer;

using Microsoft.AspNetCore.Http;
using Moq;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Planning;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.Core.Tests.Storage;
using MuDynasty.Launcher.Core.Transfer;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks the resumable download.</summary>
[TestFixture]
public class UpdateDownloaderTests
{
    private const int Large = 100_000;

    private EngineHarness _engine = null!;

    /// <summary>Starts the server.</summary>
    /// <returns>The task.</returns>
    [SetUp]
    public async Task SetUpAsync() => this._engine = await EngineHarness.StartAsync().ConfigureAwait(false);

    /// <summary>Stops the server.</summary>
    /// <returns>The task.</returns>
    [TearDown]
    public async Task TearDownAsync() => await this._engine.DisposeAsync().ConfigureAwait(false);

    /// <summary>Compressed and stored files are staged, and neighbours are requested together.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StagesEveryFileWithOneRequestPerPackAsync()
    {
        var builder = this.Standard()
            .AddFile("Data/packed.txt", TestContent.Text(new string('a', 50_000)), FileKind.Data, ObjectEncoding.Zstd);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        var progress = new ListProgress<TransferProgress>();

        var staged = await this._engine.Downloader().DownloadAsync(plan, progress, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        var packSize = builder.BuildPacks().Packs.Single().Value.Length;
        Assert.That(this._engine.Cdn.Requests.Select(request => request.Range), Is.EqualTo(new[] { $"bytes=0-{packSize - 1}" }));
        Assert.That(this.CacheFiles(), Is.Empty);
        var last = progress.Reports[^1];
        Assert.That(last.BytesDone, Is.EqualTo(plan.FetchPackedBytes).And.EqualTo(last.BytesTotal));
        Assert.That(last.FilesDone, Is.EqualTo(plan.ToFetch.Count).And.EqualTo(last.FilesTotal));
        Assert.That(progress.Reports.Select(report => report.FilesDone), Is.Ordered);
        Assert.That(Directory.EnumerateFileSystemEntries(this._engine.Layout.GameDirectory), Is.Empty);
    }

    /// <summary>Ranges are joined across small gaps and split at gaps of 64 KB.</summary>
    /// <param name="gap">The size of the unwanted file between two wanted ones.</param>
    /// <param name="requests">The expected number of requests.</param>
    /// <returns>The task.</returns>
    [TestCase((64 * 1024) - 1, 1)]
    [TestCase(64 * 1024, 2)]
    public async Task JoinsNeighbouringRangesAsync(int gap, int requests)
    {
        var between = TestContent.Random(gap, 7);
        var builder = this._engine.NewManifest()
            .AddFile("Main.exe", TestContent.Random(1000, 1), FileKind.Executable)
            .AddFile("between", between)
            .AddFile("last", TestContent.Random(2000, 2));
        this._engine.Install.WriteGameFile("between", between);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        Assert.That(staged.FullPaths, Has.Count.EqualTo(2));
        AssertStaged(builder, plan, staged);
        Assert.That(this._engine.Cdn.Requests, Has.Count.EqualTo(requests));
        if (requests == 2)
        {
            Assert.That(
                this._engine.Cdn.Requests.Select(request => request.Range),
                Is.EqualTo(new[] { "bytes=0-999", $"bytes={1000 + gap}-{1000 + gap + 1999}" }));
        }
    }

    /// <summary>Several packs are downloaded in parallel.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DownloadsSeveralPacksAsync()
    {
        var builder = this._engine.NewManifest()
            .AddFile("Main.exe", TestContent.Random(13 * 1024 * 1024, 1), FileKind.Executable)
            .AddFile("second", TestContent.Random(13 * 1024 * 1024, 2));
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(this._engine.Cdn.Requests.Select(request => request.Path).Distinct(), Has.Exactly(2).Items);
    }

    /// <summary>A cut connection is resumed where it broke off.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ResumesACutDownloadWithARangeAsync()
    {
        var builder = this._engine.NewManifest().AddFile("Main.exe", TestContent.Random(Large, 1), FileKind.Executable);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        this._engine.Cdn.Inject(Fault.CutAfter(60_000));

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        var ranges = this._engine.Cdn.Requests.Select(request => request.Range!).ToList();
        Assert.That(ranges, Has.Count.GreaterThanOrEqualTo(2));
        Assert.That(ranges[0], Is.EqualTo($"bytes=0-{Large - 1}"));
        var resumedAt = long.Parse(ranges[1]["bytes=".Length..ranges[1].IndexOf('-', StringComparison.Ordinal)], CultureInfo.InvariantCulture);
        Assert.That(resumedAt, Is.GreaterThan(0).And.LessThanOrEqualTo(60_000));
        Assert.That(this._engine.Delays, Is.Not.Empty);
    }

    /// <summary>A partial object of an earlier run is completed.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task CompletesAPartialObjectAsync()
    {
        var content = TestContent.Random(Large, 1);
        var builder = this._engine.NewManifest().AddFile("Main.exe", content, FileKind.Executable);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        await File.WriteAllBytesAsync(this.PartPath(plan, 0), content[..30_000]).ConfigureAwait(false);

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(this._engine.Cdn.Requests.Single().Range, Is.EqualTo($"bytes=30000-{Large - 1}"));
    }

    /// <summary>A complete or an oversized partial object needs no or a whole new download.</summary>
    /// <param name="length">The length of the leftover.</param>
    /// <param name="valid">Whether its bytes are the right ones.</param>
    /// <param name="requests">The expected requests.</param>
    /// <returns>The task.</returns>
    [TestCase(Large, true, 0)]
    [TestCase(Large, false, 1)]
    [TestCase(Large + 5, true, 1)]
    public async Task ChecksLeftoverObjectsAsync(int length, bool valid, int requests)
    {
        var content = TestContent.Random(Large, 1);
        var builder = this._engine.NewManifest().AddFile("Main.exe", content, FileKind.Executable);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        var leftover = new byte[length];
        if (valid)
        {
            content.CopyTo(leftover, 0);
        }

        await File.WriteAllBytesAsync(this.PartPath(plan, 0), leftover).ConfigureAwait(false);

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(this._engine.Cdn.Requests, Has.Count.EqualTo(requests));
    }

    /// <summary>After status 416 the partial data is dropped and the request has no range.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StartsOverWithoutARangeAfter416Async()
    {
        var content = TestContent.Random(Large, 1);
        var builder = this._engine.NewManifest().AddFile("Main.exe", content, FileKind.Executable);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        await File.WriteAllBytesAsync(this.PartPath(plan, 0), new byte[500]).ConfigureAwait(false);
        this._engine.Cdn.Inject(Fault.Status(416));

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(
            this._engine.Cdn.Requests.Select(request => request.Range),
            Is.EqualTo(new[] { $"bytes=500-{Large - 1}", null }));
        Assert.That(this.CacheFiles(), Is.Empty);
    }

    /// <summary>A server without ranges sends the whole pack, which is cut apart.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task CutsAWholePackApartWhenRangesAreIgnoredAsync()
    {
        var builder = this.Standard();
        var middle = TestContent.Random(Large, 5);
        builder.AddFile("installed", middle).AddFile("after", TestContent.Random(300, 6));
        this._engine.Install.WriteGameFile("installed", middle);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        this._engine.Cdn.Inject(Fault.IgnoreRange());

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(this._engine.Cdn.Requests, Has.Count.EqualTo(1));
        Assert.That(this.CacheFiles(), Is.Empty);
    }

    /// <summary>A partial pack is resumed with a range.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ResumesAPartialPackAsync()
    {
        var builder = this.Standard();
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        var (hash, pack) = builder.BuildPacks().Packs.Single();
        await File.WriteAllBytesAsync(Path.Combine(this._engine.Layout.PacksDirectory, hash + ".part"), pack[..1000]).ConfigureAwait(false);

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(this._engine.Cdn.Requests.Single().Range, Is.EqualTo("bytes=1000-"));
        Assert.That(this.CacheFiles(), Is.Empty);
    }

    /// <summary>A partial pack on a server without ranges is written anew.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RewritesAPartialPackWhenRangesAreIgnoredAsync()
    {
        var builder = this.Standard();
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        var hash = builder.BuildPacks().Packs.Single().Key;
        await File.WriteAllBytesAsync(Path.Combine(this._engine.Layout.PacksDirectory, hash + ".part"), new byte[1000]).ConfigureAwait(false);
        this._engine.Cdn.Inject(Fault.IgnoreRange());

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
    }

    /// <summary>A complete or damaged partial pack is cut apart or fetched again.</summary>
    /// <param name="valid">Whether the leftover has the right bytes.</param>
    /// <param name="requests">The expected requests.</param>
    /// <returns>The task.</returns>
    [TestCase(true, 0)]
    [TestCase(false, 1)]
    public async Task ChecksACompleteLeftoverPackAsync(bool valid, int requests)
    {
        var builder = this.Standard();
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        var (hash, pack) = builder.BuildPacks().Packs.Single();
        await File.WriteAllBytesAsync(Path.Combine(this._engine.Layout.PacksDirectory, hash + ".part"), valid ? pack : new byte[pack.Length]).ConfigureAwait(false);

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(this._engine.Cdn.Requests, Has.Count.EqualTo(requests));
    }

    /// <summary>A pack which answers 416 to a resume starts from the beginning.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RestartsAPackAfter416Async()
    {
        var builder = this.Standard();
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        var hash = builder.BuildPacks().Packs.Single().Key;
        await File.WriteAllBytesAsync(Path.Combine(this._engine.Layout.PacksDirectory, hash + ".part"), new byte[10]).ConfigureAwait(false);
        this._engine.Cdn.Inject(Fault.Status(416));

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(this._engine.Cdn.Requests.Select(request => request.Range), Is.EqualTo(new[] { "bytes=10-", null }));
    }

    /// <summary>Wrong bytes are retried once from zero, then the next mirror is used.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task MovesToTheSecondMirrorAfterTwoCorruptDownloadsAsync()
    {
        var builder = this._engine.NewManifest("a/", "b/").AddFile("Main.exe", TestContent.Random(Large, 1), FileKind.Executable);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        var hash = builder.BuildPacks().Packs.Single().Key;
        this._engine.Cdn.Inject(Fault.CorruptByte(50), "a/" + hash);

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(
            this._engine.Cdn.Requests.Select(request => (request.Path, request.Range)),
            Is.EqualTo(new[]
            {
                ("a/" + hash, $"bytes=0-{Large - 1}"),
                ("a/" + hash, $"bytes=0-{Large - 1}"),
                ("b/" + hash, $"bytes=0-{Large - 1}"),
            }));
    }

    /// <summary>When every mirror fails, the file is named, after growing waits.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FailsWhenNoMirrorDeliversAsync()
    {
        var builder = this._engine.NewManifest("a/", "b/").AddFile("Main.exe", TestContent.Text("MZ"), FileKind.Executable);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        this._engine.Cdn.Inject(Fault.Status(503, 100));

        var error = Assert.ThrowsAsync<ObjectUnavailableException>(
            async () => await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false))!;

        Assert.That(error.File.Path.Value, Is.EqualTo("Main.exe"));
        Assert.That(this._engine.Cdn.Requests, Has.Count.EqualTo(14));
        Assert.That(this._engine.Delays, Has.Count.EqualTo(12));
        Assert.That(this._engine.Delays[0].TotalMilliseconds, Is.InRange(125, 250));
        Assert.That(this._engine.Delays[1].TotalMilliseconds, Is.InRange(250, 500));
    }

    /// <summary>An outage of a few seconds on the only mirror does not end the download.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SurvivesAShortOutageAsync()
    {
        var builder = this._engine.NewManifest().AddFile("Main.exe", TestContent.Text("MZ"), FileKind.Executable);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        this._engine.Cdn.Inject(Fault.Status(503, 6));

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(this._engine.Delays, Has.Count.EqualTo(6));

        // Even with the shortest random waits, the network may be gone for this long.
        Assert.That(this._engine.Delays.Sum(delay => delay.TotalSeconds), Is.GreaterThanOrEqualTo(7.8));
    }

    /// <summary>A status which says "try again" is tried again on the same mirror.</summary>
    /// <param name="status">The status.</param>
    /// <returns>The task.</returns>
    [TestCase(408)]
    [TestCase(429)]
    [TestCase(500)]
    [TestCase(502)]
    [TestCase(504)]
    public async Task RetriesATransientStatusAsync(int status)
    {
        var builder = this._engine.NewManifest().AddFile("Main.exe", TestContent.Text("MZ"), FileKind.Executable);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        this._engine.Cdn.Inject(Fault.Status(status));

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(this._engine.Cdn.Requests, Has.Count.EqualTo(2));
        Assert.That(this._engine.Delays, Has.Count.EqualTo(1));
    }

    /// <summary>A status which will not change goes to the next mirror at once, without waiting.</summary>
    /// <param name="status">The status.</param>
    /// <returns>The task.</returns>
    [TestCase(400)]
    [TestCase(401)]
    [TestCase(403)]
    [TestCase(404)]
    [TestCase(410)]
    public async Task DoesNotRetryAPermanentStatusAsync(int status)
    {
        var builder = this._engine.NewManifest("a/", "b/").AddFile("Main.exe", TestContent.Text("MZ"), FileKind.Executable);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        this._engine.Cdn.Inject(Fault.Status(status, 100));

        Assert.ThrowsAsync<ObjectUnavailableException>(
            async () => await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false));

        Assert.That(this._engine.Cdn.Requests.Select(request => request.Path[..1]), Is.EqualTo(new[] { "a", "b" }));
        Assert.That(this._engine.Delays, Is.Empty);
    }

    /// <summary>A silent server is abandoned after the timeout.</summary>
    /// <returns>The task.</returns>
    [Test]
    [Category("Slow")]
    public async Task AbandonsASilentServerAsync()
    {
        this._engine.Transfer = new TransferOptions(AttemptsPerMirror: 2, RequestTimeout: TimeSpan.FromSeconds(1));
        var builder = this._engine.NewManifest("a/", "b/").AddFile("Main.exe", TestContent.Text("MZ"), FileKind.Executable);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        var hash = builder.BuildPacks().Packs.Single().Key;
        this._engine.Cdn.Inject(Fault.Hang(), "a/" + hash);

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(this._engine.Cdn.Requests.Select(request => request.Path[..1]), Is.EqualTo(new[] { "a", "a", "b" }));
    }

    /// <summary>The timeout measures time without progress, and the limiter sees every byte.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ASlowButSteadyDownloadSucceedsUnderALimitAsync()
    {
        this._engine.Transfer = new TransferOptions(RequestTimeout: TimeSpan.FromSeconds(1));
        var builder = this._engine.NewManifest().AddFile("Main.exe", TestContent.Random(3000, 1), FileKind.Executable);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        this._engine.Cdn.Inject(Fault.Throttle(2000));
        long counted = 0;
        var limiter = new Mock<IBandwidthLimiter>();
        limiter.SetupGet(mock => mock.MaxBytesPerSecond).Returns(1_000_000);
        limiter.Setup(mock => mock.WaitAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Callback((int bytes, CancellationToken _) => Interlocked.Add(ref counted, bytes))
            .Returns(ValueTask.CompletedTask);

        var staged = await this._engine.Downloader(limiter.Object).DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(counted, Is.EqualTo(3000));
        Assert.That(this._engine.Cdn.Requests, Has.Count.EqualTo(1));
    }

    /// <summary>Data which expands beyond the size is stopped at the size and not tried again.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StopsACompressionBombAsync()
    {
        var builder = this._engine.NewManifest("a/", "b/")
            .AddFile("Main.exe", TestContent.Text("MZ"), FileKind.Executable)
            .AddFile("bomb", new byte[8 * 1024 * 1024], FileKind.Data, ObjectEncoding.Zstd)
            .Mutate(document => document["files"]![1]!["size"] = 1000);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);

        var error = Assert.ThrowsAsync<ObjectUnavailableException>(
            async () => await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false))!;

        Assert.That(error.File.Path.Value, Is.EqualTo("bomb"));
        Assert.That(error.InnerException, Is.TypeOf<InvalidDataException>());
        Assert.That(this._engine.Cdn.Requests, Has.Count.EqualTo(1));
        Assert.That(
            Directory.GetFiles(this._engine.Layout.StagedDirectory).Select(path => new FileInfo(path).Length),
            Has.All.LessThanOrEqualTo(1000));
        Assert.That(Directory.GetFiles(this._engine.Layout.StagedDirectory, "*.tmp"), Is.Empty);
    }

    /// <summary>Stored bytes which do not give the file are refused.</summary>
    /// <param name="property">The wrong property.</param>
    /// <param name="value">Its value.</param>
    /// <returns>The task.</returns>
    [TestCase("encoding", "zstd")]
    [TestCase("size", null)]
    public async Task RefusesDataWhichDoesNotGiveTheFileAsync(string property, string? value)
    {
        var builder = this._engine.NewManifest()
            .AddFile("Main.exe", TestContent.Text("MZ"), FileKind.Executable)
            .AddFile("broken", TestContent.Text("not compressed at all"), FileKind.Data, value is null ? ObjectEncoding.Zstd : ObjectEncoding.Identity)
            .Mutate(document =>
            {
                if (value is null)
                {
                    document["files"]![1]![property] = 500;
                }
                else
                {
                    document["files"]![1]!["object"]![property] = value;
                }
            });
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);

        Assert.That(
            async () => await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false),
            Throws.TypeOf<ObjectUnavailableException>());
    }

    /// <summary>A server which sends more than asked for cannot make a file grow.</summary>
    /// <param name="wholePack">Whether it answers 200 with the whole pack.</param>
    /// <returns>The task.</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task NeverWritesMoreThanExpectedAsync(bool wholePack)
    {
        var builder = this.Standard();
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        var (hash, pack) = builder.BuildPacks().Packs.Single();
        this._engine.Cdn.Handle("packs/" + hash, async context =>
        {
            if (!wholePack)
            {
                context.Response.StatusCode = StatusCodes.Status206PartialContent;
                context.Response.Headers.ContentRange = $"bytes 0-{pack.Length - 1}/{pack.Length}";
            }

            await context.Response.Body.WriteAsync(pack, context.RequestAborted).ConfigureAwait(false);
            await context.Response.Body.WriteAsync(new byte[200_000], context.RequestAborted).ConfigureAwait(false);
        });

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(this.CacheFiles(), Is.Empty);
    }

    /// <summary>An answer for another range is not written anywhere.</summary>
    [Test]
    public async Task RefusesAnotherRangeAsync()
    {
        var builder = this.Standard();
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        var hash = builder.BuildPacks().Packs.Single().Key;
        this._engine.Cdn.Handle("packs/" + hash, async context =>
        {
            context.Response.StatusCode = StatusCodes.Status206PartialContent;
            context.Response.Headers.ContentRange = "bytes 5-9/10";
            await context.Response.Body.WriteAsync(new byte[5], context.RequestAborted).ConfigureAwait(false);
        });

        Assert.That(
            async () => await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false),
            Throws.TypeOf<ObjectUnavailableException>());
        Assert.That(this.CacheFiles(), Is.Empty);
    }

    /// <summary>Without room nothing is requested.</summary>
    [Test]
    public async Task ChecksTheFreeSpaceFirstAsync()
    {
        var builder = this.Standard();
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        var packSize = builder.BuildPacks().Packs.Single().Value.Length;
        var required = (plan.FetchPackedBytes + plan.FetchFinalBytes + packSize) * 11 / 10;
        var disk = new Mock<IDiskSpaceProbe>();
        disk.Setup(mock => mock.GetAvailableBytes(this._engine.Layout.Root)).Returns(required - 1);

        var error = Assert.ThrowsAsync<InsufficientDiskSpaceException>(
            async () => await this._engine.Downloader(diskSpace: disk.Object).DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false))!;

        Assert.That(error.RequiredBytes, Is.EqualTo(required));
        Assert.That(error.AvailableBytes, Is.EqualTo(required - 1));
        Assert.That(this._engine.Cdn.Requests, Is.Empty);
    }

    /// <summary>Room is kept for as many whole packs as are downloaded at once, the largest first.</summary>
    /// <param name="parallelism">The packs at once.</param>
    /// <param name="partial">The bytes of the larger pack which are on disk already.</param>
    /// <returns>The task.</returns>
    [TestCase(1, 0)]
    [TestCase(8, 0)]
    [TestCase(1, 12 * 1024 * 1024)]
    [TestCase(8, 1000)]
    public async Task ReservesRoomForWholePacksAsync(int parallelism, int partial)
    {
        const int Larger = 14 * 1024 * 1024;
        const int Smaller = 13 * 1024 * 1024;
        this._engine.Transfer = new TransferOptions(Parallelism: parallelism);
        var builder = this._engine.NewManifest()
            .AddFile("Main.exe", TestContent.Random(Larger, 1), FileKind.Executable)
            .AddFile("second", TestContent.Random(Smaller, 2));
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        var packs = builder.BuildPacks().Packs;
        Assert.That(packs, Has.Count.EqualTo(2));
        var larger = packs.Single(pack => pack.Value.Length == Larger);
        if (partial > 0)
        {
            var path = Path.Combine(this._engine.Layout.PacksDirectory, larger.Key + ".part");
            await File.WriteAllBytesAsync(path, larger.Value[..partial]).ConfigureAwait(false);
        }

        long[] open = [Larger - partial, Smaller];
        var reserve = parallelism == 1 ? open.Max() : open.Sum();
        var disk = new Mock<IDiskSpaceProbe>();

        var error = Assert.ThrowsAsync<InsufficientDiskSpaceException>(
            async () => await this._engine.Downloader(diskSpace: disk.Object).DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false))!;

        Assert.That(error.RequiredBytes, Is.EqualTo((plan.FetchPackedBytes + plan.FetchFinalBytes + reserve) * 11 / 10));
        Assert.That(this._engine.Cdn.Requests, Is.Empty);
    }

    /// <summary>A drive which fills up during the download is reported as such, and the download resumes.</summary>
    /// <param name="errorCode">The Windows error.</param>
    /// <returns>The task.</returns>
    [TestCase(112, TestName = "ReportsAFullDiskAsync(ERROR_DISK_FULL)")]
    [TestCase(39, TestName = "ReportsAFullDiskAsync(ERROR_HANDLE_DISK_FULL)")]
    public async Task ReportsAFullDiskAsync(int errorCode)
    {
        var builder = this.Standard();
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        var packSize = builder.BuildPacks().Packs.Single().Value.Length;
        var required = (plan.FetchPackedBytes + plan.FetchFinalBytes + packSize) * 11 / 10;
        var disk = new Mock<IDiskSpaceProbe>();
        disk.SetupSequence(mock => mock.GetAvailableBytes(this._engine.Layout.Root)).Returns(long.MaxValue).Returns(123);
        var downloader = this._engine.Downloader(diskSpace: disk.Object, hasher: FailingHasher(errorCode));

        var error = Assert.ThrowsAsync<InsufficientDiskSpaceException>(
            async () => await downloader.DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false))!;

        Assert.That((error.RequiredBytes, error.AvailableBytes), Is.EqualTo((required, 123L)));
        Assert.That(this.CacheFiles(), Is.Not.Empty);
        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);
        AssertStaged(builder, plan, staged);
    }

    /// <summary>Other disk errors are passed on as they are.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task PassesOtherDiskErrorsOnAsync()
    {
        const int AccessDenied = 5;
        var plan = await this.PlanAsync(this.Standard()).ConfigureAwait(false);
        var downloader = this._engine.Downloader(hasher: FailingHasher(AccessDenied));

        Assert.That(
            async () => await downloader.DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false),
            Throws.TypeOf<IOException>());
    }

    /// <summary>What is staged already needs neither room nor a request.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ReusesStagedFilesAsync()
    {
        var builder = this.Standard();
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);
        var before = this._engine.Cdn.Requests.Count;
        var disk = new Mock<IDiskSpaceProbe>();

        var staged = await this._engine.Downloader(diskSpace: disk.Object).DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(this._engine.Cdn.Requests, Has.Count.EqualTo(before));
        disk.Verify(mock => mock.GetAvailableBytes(It.IsAny<string>()), Times.Never);
    }

    /// <summary>A damaged staged file is downloaded again.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ReplacesADamagedStagedFileAsync()
    {
        var builder = this.Standard();
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);
        var path = staged.FullPaths[plan.ToFetch[0].Path];
        await File.WriteAllBytesAsync(path, new byte[plan.ToFetch[0].Size]).ConfigureAwait(false);

        staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
    }

    /// <summary>Pausing keeps what is there, and resuming does not download finished parts again.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task CancelsAndResumesAsync()
    {
        var builder = this._engine.NewManifest()
            .AddFile("first", TestContent.Random(1000, 1))
            .AddFile("Main.exe", TestContent.Random(600_000, 2), FileKind.Executable);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        using var pause = new CancellationTokenSource();
        var progress = new ListProgress<TransferProgress>(report =>
        {
            if (report.FilesDone == 1)
            {
                pause.Cancel();
            }
        });

        Assert.That(
            async () => await this._engine.Downloader().DownloadAsync(plan, progress, pause.Token).ConfigureAwait(false),
            Throws.InstanceOf<OperationCanceledException>());
        Assert.That(Directory.GetFiles(this._engine.Layout.StagedDirectory), Has.Length.EqualTo(1));
        var partial = Directory.GetFiles(this._engine.Layout.ObjectsDirectory).Sum(path => new FileInfo(path).Length);
        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(this._engine.Cdn.Requests[^1].Range, Is.EqualTo($"bytes={1000 + partial}-600999"));
    }

    /// <summary>Equal files share one staged file, and empty files need no data.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task HandlesEqualAndEmptyFilesAsync()
    {
        var builder = this.Standard()
            .AddFile("copy/one", TestContent.Text("twice"))
            .AddFile("copy/two", TestContent.Text("twice"))
            .AddFile("empty", [])
            .AddFile("empty.zst", [], FileKind.Data, ObjectEncoding.Zstd);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(staged.FullPaths[ManifestPath.Create("copy/one")], Is.EqualTo(staged.FullPaths[ManifestPath.Create("copy/two")]));
    }

    /// <summary>An empty plan downloads nothing.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task EmptyPlanDoesNothingAsync()
    {
        var plan = await this.PlanAsync(this.Standard()).ConfigureAwait(false);
        plan = plan with { ToFetch = [], FetchFinalBytes = 0, FetchPackedBytes = 0 };

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        Assert.That(staged.FullPaths, Is.Empty);
        Assert.That(this._engine.Cdn.Requests, Is.Empty);
    }

    /// <summary>A redirection to another host is not followed, one on an allowed host is.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ChecksRedirectionsAsync()
    {
        var builder = this._engine.NewManifest("a/", "b/", "c/").AddFile("Main.exe", TestContent.Text("MZ"), FileKind.Executable);
        var plan = await this.PlanAsync(builder).ConfigureAwait(false);
        var (hash, pack) = builder.BuildPacks().Packs.Single();
        this._engine.Cdn.Redirect("a/" + hash, new Uri("https://evil.invalid/" + hash));
        this._engine.Cdn.Redirect("b/" + hash, this._engine.Cdn.UrlOf("moved"));
        this._engine.Cdn.Add("moved", pack);

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertStaged(builder, plan, staged);
        Assert.That(this._engine.Cdn.Requests.Select(request => request.Path), Is.EqualTo(new[] { "a/" + hash, "b/" + hash, "moved" }));
    }

    /// <summary>A junction inside the cache which leads outside is not written through.</summary>
    /// <param name="folder">The replaced folder.</param>
    /// <returns>The task.</returns>
    [TestCase("objects")]
    [TestCase("staged")]
    [TestCase("packs")]
    public async Task DoesNotWriteThroughAJunctionAsync(string folder)
    {
        var plan = await this.PlanAsync(this.Standard()).ConfigureAwait(false);
        var outside = Path.Combine(this._engine.Install.Root, "outside");
        Junction.Create(Path.Combine(this._engine.Layout.CacheDirectory, folder), outside);
        this._engine.Cdn.Inject(Fault.IgnoreRange());

        Assert.That(
            async () => await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false),
            Throws.InstanceOf<UnsafePathException>());
        Assert.That(Directory.EnumerateFileSystemEntries(outside), Is.Empty);
    }

    // The first disk access while a downloaded object is staged fails with the Windows error.
    private static IFileHasher FailingHasher(int errorCode)
    {
        var hasher = new Mock<IFileHasher>();
        hasher.Setup(mock => mock.HashFileAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(() => ValueTask.FromException<Sha256Hash>(new IOException("The drive failed.", unchecked((int)0x80070000) | errorCode)));
        return hasher.Object;
    }

    private static void AssertStaged(ManifestBuilder builder, UpdatePlan plan, StagedSet staged)
    {
        Assert.That(staged.FullPaths.Keys, Is.EquivalentTo(plan.ToFetch.Select(file => file.Path)));
        foreach (var file in builder.Files.Where(file => staged.FullPaths.ContainsKey(ManifestPath.Create(file.Path))))
        {
            // Compared as spans: comparing large arrays element by element takes seconds.
            var bytes = File.ReadAllBytes(staged.FullPaths[ManifestPath.Create(file.Path)]);
            Assert.That(bytes.AsSpan().SequenceEqual(file.Content.Span), Is.True, file.Path);
        }
    }

    private ManifestBuilder Standard() => this._engine.NewManifest()
        .AddFile("Main.exe", TestContent.Random(5000, 1), FileKind.Executable)
        .AddFile("Data/a.bin", TestContent.Random(700, 2))
        .AddFile("Data/b.txt", TestContent.Text(new string('b', 3000)), FileKind.Critical, ObjectEncoding.Zstd);

    private Task<UpdatePlan> PlanAsync(ManifestBuilder builder) => this._engine.PlanAsync(this._engine.Publish(builder));

    private string PartPath(UpdatePlan plan, int file)
        => Path.Combine(this._engine.Layout.ObjectsDirectory, plan.ToFetch[file].Object.PackedSha256 + ".part");

    private string[] CacheFiles() =>
    [
        .. Directory.GetFiles(this._engine.Layout.ObjectsDirectory),
        .. Directory.GetFiles(this._engine.Layout.PacksDirectory),
    ];
}
