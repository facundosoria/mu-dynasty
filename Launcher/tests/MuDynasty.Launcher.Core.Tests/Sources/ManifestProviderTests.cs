// <copyright file="ManifestProviderTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Sources;

using Microsoft.AspNetCore.Http;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.Core.Tests.Storage;
using MuDynasty.Launcher.Core.Tests.Transfer;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks how the keys document and the manifest are obtained.</summary>
[TestFixture]
public class ManifestProviderTests
{
    private const string CdnManifest = "manifests/stable.json";
    private const string WebManifest = "web/stable.json";
    private const string CdnKeys = "manifests/keys.json";
    private const string WebKeys = "web/keys.json";

    private EngineHarness _engine = null!;

    /// <summary>Starts the server with valid keys on the CDN.</summary>
    /// <returns>The task.</returns>
    [SetUp]
    public async Task SetUpAsync()
    {
        this._engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        this._engine.Cdn.Add(CdnKeys, new KeysBuilder().BuildEnvelope());
    }

    /// <summary>Stops the server.</summary>
    /// <returns>The task.</returns>
    [TearDown]
    public async Task TearDownAsync() => await this._engine.DisposeAsync().ConfigureAwait(false);

    /// <summary>The keys come first, then the manifest; both versions are remembered.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task GetsKeysThenManifestAndRemembersThemAsync()
    {
        this.Serve(CdnManifest, 20);

        var manifest = await this.GetAsync().ConfigureAwait(false);
        var state = await this.StateAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(manifest.Manifest.Sequence, Is.EqualTo(20));
            Assert.That(this._engine.Cdn.Requests.Select(request => request.Path), Is.EqualTo(new[] { CdnKeys, CdnManifest }));
            Assert.That(state.LastSequence, Is.EqualTo(20));
            Assert.That(state.LastKeysVersion, Is.EqualTo(KeysBuilder.DefaultVersion));
            Assert.That(File.ReadAllBytes(this._engine.Layout.KeysCachePath), Is.EqualTo(new KeysBuilder().BuildEnvelope()));
        });
    }

    /// <summary>The channel replaces the placeholder of the address.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UsesTheConfiguredChannelAsync()
    {
        var builder = new ManifestBuilder { Channel = "test" };
        var options = this._engine.Options() with { Channel = ManifestChannel.Test };
        builder.BaseUrls.Clear();
        builder.BaseUrls.Add(this._engine.Cdn.UrlOf("packs/").AbsoluteUri);
        this._engine.Cdn.Add("manifests/test.json", builder.BuildEnvelope(TestKeys.PubTest, TestKeys.Exec));

        var manifest = await this._engine.Provider(options).GetLatestAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.That(manifest.Manifest.Channel, Is.EqualTo(ManifestChannel.Test));
    }

    /// <summary>A failing CDN is replaced by the web.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FallsBackToTheWebWhenTheCdnFailsAsync()
    {
        this.Serve(CdnManifest, 20);
        this.Serve(WebManifest, 21);
        this._engine.Cdn.Inject(Fault.Status(500), CdnManifest);

        Assert.That((await this.GetAsync().ConfigureAwait(false)).Manifest.Sequence, Is.EqualTo(21));
    }

    /// <summary>A mirror which is behind the last accepted sequence is skipped.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SkipsASourceWhichIsBehindAsync()
    {
        await this._engine.StateStore.SaveAsync(new LauncherState(25, null, false, 0), CancellationToken.None).ConfigureAwait(false);
        this.Serve(CdnManifest, 20);
        this.Serve(WebManifest, 30);

        var manifest = await this.GetAsync().ConfigureAwait(false);

        Assert.That(manifest.Manifest.Sequence, Is.EqualTo(30));
        Assert.That((await this.StateAsync().ConfigureAwait(false)).LastSequence, Is.EqualTo(30));
    }

    /// <summary>The compiled minimum sequence holds without a state.</summary>
    [Test]
    public void CompiledMinimumSequenceIsEnforced()
    {
        this.Serve(CdnManifest, 20);
        var options = this._engine.Options() with { CompiledMinimumSequence = 21 };

        var error = Assert.ThrowsAsync<ManifestUnavailableException>(
            async () => await this._engine.Provider(options).GetLatestAsync(CancellationToken.None).ConfigureAwait(false))!;

        Assert.That(Reasons(error), Does.Contain(ManifestRejectionReason.SequenceRollback));
    }

    /// <summary>A host which is not allowed is never asked.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DoesNotRequestAHostWhichIsNotAllowedAsync()
    {
        this.Serve(WebManifest, 20);
        var options = this._engine.Options();
        options = options with
        {
            Endpoints = options.Endpoints with
            {
                ManifestUrls = [new Uri("https://evil.invalid/{channel}.json"), this._engine.Cdn.UrlOf("web/{channel}.json")],
            },
        };
        using var recorder = new RecordingHandler(LauncherHttp());
        using var client = new HttpClient(recorder);

        await this._engine.Provider(options, client).GetLatestAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.That(recorder.Urls.Select(url => url.Host), Has.None.EqualTo("evil.invalid"));
    }

    /// <summary>Plain http is refused without the test option.</summary>
    [Test]
    public void LoopbackHttpNeedsTheTestOption()
    {
        var options = this._engine.Options();
        options = options with { Endpoints = options.Endpoints with { AllowLoopbackHttp = false } };

        var error = Assert.ThrowsAsync<ManifestUnavailableException>(
            async () => await this._engine.Provider(options).GetLatestAsync(CancellationToken.None).ConfigureAwait(false))!;

        Assert.That(error.Attempts.Select(attempt => attempt.Failure), Is.All.EqualTo(ManifestFetchFailure.HostNotAllowed));
        Assert.That(this._engine.Cdn.Requests, Is.Empty);
    }

    /// <summary>R13: a manifest which names a host which is not allowed is rejected and not remembered.</summary>
    /// <param name="url">The base URL of the manifest.</param>
    /// <returns>The task.</returns>
    [TestCase("https://evil.invalid/packs/")]
    [TestCase("http://cdn.allowed.invalid/packs/")]
    [TestCase("http://192.0.2.1/packs/")]
    public async Task RejectsAManifestWithAForbiddenBaseUrlAsync(string url)
    {
        var builder = new ManifestBuilder();
        builder.BaseUrls.Clear();
        builder.BaseUrls.Add(url);
        this._engine.Cdn.Add(CdnManifest, builder.BuildEnvelope());

        var error = Assert.ThrowsAsync<ManifestUnavailableException>(this.GetAsync)!;

        Assert.That(Reasons(error), Does.Contain(ManifestRejectionReason.InvalidUrl));
        Assert.That((await this.StateAsync().ConfigureAwait(false)).LastSequence, Is.Zero);
    }

    /// <summary>R13 also covers the launcher feed.</summary>
    [Test]
    public void RejectsAManifestWithAForbiddenLauncherFeed()
    {
        var builder = this._engine.NewManifest().AddFile("Main.exe", TestContent.Text("MZ"), FileKind.Executable);
        builder.WithLauncher(feed: "https://evil.invalid/feed/");
        this._engine.Cdn.Add(CdnManifest, builder.BuildEnvelope());

        var error = Assert.ThrowsAsync<ManifestUnavailableException>(this.GetAsync)!;

        Assert.That(Reasons(error), Does.Contain(ManifestRejectionReason.InvalidUrl));
    }

    /// <summary>An https URL on an allowed host passes R13.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AcceptsHttpsOnAnAllowedHostAsync()
    {
        var builder = new ManifestBuilder();
        builder.BaseUrls.Clear();
        builder.BaseUrls.Add("https://CDN.allowed.invalid/packs/");
        this._engine.Cdn.Add(CdnManifest, builder.BuildEnvelope());

        Assert.That((await this.GetAsync().ConfigureAwait(false)).Manifest.Sequence, Is.EqualTo(ManifestBuilder.DefaultSequence));
    }

    /// <summary>An endless document is not read beyond the size limit of the envelope.</summary>
    [Test]
    public void StopsReadingAnOversizedManifest()
    {
        const long Endless = 64L * 1024 * 1024;
        this._engine.Cdn.Handle(CdnManifest, async context =>
        {
            var block = new byte[64 * 1024];
            for (long written = 0; written < Endless; written += block.Length)
            {
                await context.Response.Body.WriteAsync(block, context.RequestAborted).ConfigureAwait(false);
            }

            // A reader without a limit waits here for the rest of the document until the test gives up.
            await Task.Delay(Timeout.Infinite, context.RequestAborted).ConfigureAwait(false);
        });

        // Reading without a limit would never end, so the test gives up after a minute.
        using var giveUp = new CancellationTokenSource(TimeSpan.FromMinutes(1));
        var error = Assert.ThrowsAsync<ManifestUnavailableException>(
            async () => await this._engine.Provider().GetLatestAsync(giveUp.Token).ConfigureAwait(false))!;

        Assert.That(Reasons(error), Does.Contain(ManifestRejectionReason.EnvelopeTooLarge));
    }

    /// <summary>When nothing answers well, every attempt is reported.</summary>
    [Test]
    public void ReportsEveryAttempt()
    {
        this._engine.Cdn.Add(WebManifest, TestContent.Text("garbage"));

        var error = Assert.ThrowsAsync<ManifestUnavailableException>(this.GetAsync)!;

        Assert.That(
            error.Attempts.Select(attempt => (attempt.Source.AbsolutePath, attempt.Failure)),
            Is.EqualTo(new[]
            {
                ("/" + CdnManifest, ManifestFetchFailure.HttpStatus),
                ("/" + WebManifest, ManifestFetchFailure.Rejected),
            }));
    }

    /// <summary>Without any keys document nothing else is requested.</summary>
    [Test]
    public void NeedsAKeysDocument()
    {
        this._engine.Cdn.Remove(CdnKeys);

        var error = Assert.ThrowsAsync<ManifestUnavailableException>(this.GetAsync)!;

        Assert.That(error.Attempts, Has.Count.EqualTo(2));
        Assert.That(this._engine.Cdn.Requests.Select(request => request.Path), Is.EqualTo(new[] { CdnKeys, WebKeys }));
    }

    /// <summary>A server which never answers counts as a network failure.</summary>
    [Test]
    public void TimesOutASilentServer()
    {
        this._engine.Transfer = new TransferOptions(RequestTimeout: TimeSpan.FromSeconds(1));
        this._engine.Cdn.Inject(Fault.Hang(), CdnManifest);

        var error = Assert.ThrowsAsync<ManifestUnavailableException>(this.GetAsync)!;

        Assert.That(error.Attempts[0].Failure, Is.EqualTo(ManifestFetchFailure.Network));
    }

    /// <summary>An unreachable server counts as a network failure.</summary>
    [Test]
    [Category("Slow")]
    public void ReportsAnUnreachableServer()
    {
        var options = this._engine.Options() with { KeysUrls = [new Uri("http://127.0.0.1:1/keys.json")] };

        var error = Assert.ThrowsAsync<ManifestUnavailableException>(
            async () => await this._engine.Provider(options).GetLatestAsync(CancellationToken.None).ConfigureAwait(false))!;

        Assert.That(error.Attempts.Single().Failure, Is.EqualTo(ManifestFetchFailure.Network));
    }

    /// <summary>Cancelling is not reported as a failing source.</summary>
    [Test]
    public void CancellationIsPassedOn()
    {
        using var cancellation = new CancellationTokenSource();
        this._engine.Cdn.Handle(CdnKeys, async context =>
        {
            await cancellation.CancelAsync().ConfigureAwait(false);
            await Task.Delay(Timeout.InfiniteTimeSpan, context.RequestAborted).ConfigureAwait(false);
        });

        Assert.That(
            async () => await this._engine.Provider().GetLatestAsync(cancellation.Token).ConfigureAwait(false),
            Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>An old keys document served after a new one is rejected, and the cached one is used.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task OldKeysAfterNewOnesAreRejectedAsync()
    {
        this.Serve(CdnManifest, 20);
        await this.GetAsync().ConfigureAwait(false);
        this._engine.Cdn.Add(CdnKeys, new KeysBuilder { Version = KeysBuilder.DefaultVersion - 1 }.BuildEnvelope());

        var manifest = await this.GetAsync().ConfigureAwait(false);

        Assert.That(manifest.Manifest.Sequence, Is.EqualTo(20));
        Assert.That((await this.StateAsync().ConfigureAwait(false)).LastKeysVersion, Is.EqualTo(KeysBuilder.DefaultVersion));
        Assert.That(await File.ReadAllBytesAsync(this._engine.Layout.KeysCachePath).ConfigureAwait(false), Is.EqualTo(new KeysBuilder().BuildEnvelope()));
    }

    /// <summary>The second keys source is used when the first one is behind.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UsesTheSecondKeysSourceAsync()
    {
        this.Serve(CdnManifest, 20);
        this._engine.Cdn.Add(WebKeys, new KeysBuilder { Version = 9 }.BuildEnvelope());
        var options = this._engine.Options() with { CompiledMinimumKeysVersion = 9 };

        await this._engine.Provider(options).GetLatestAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.That((await this.StateAsync().ConfigureAwait(false)).LastKeysVersion, Is.EqualTo(9));
    }

    /// <summary>A revoked key cannot publish, whatever sequence it claims.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RevokedKeyWithAHigherSequenceIsRejectedAsync()
    {
        this.Serve(CdnManifest, 20);
        await this.GetAsync().ConfigureAwait(false);
        var revoking = new KeysBuilder { Version = KeysBuilder.DefaultVersion + 1 }
            .ClearKeys()
            .AddKey(TestKeys.PubStableNext, ["stable"], ["client", "integrity"], TestClock.Now.AddDays(100))
            .AddKey(TestKeys.Exec, ["stable"], ["executables", "launcher"], TestClock.Now.AddDays(100));
        revoking.Revoked.Add(TestKeys.PubStable.KeyId);
        this._engine.Cdn.Add(CdnKeys, revoking.BuildEnvelope());
        this.Serve(CdnManifest, 1000);

        var error = Assert.ThrowsAsync<ManifestUnavailableException>(this.GetAsync)!;

        Assert.That(Reasons(error), Does.Contain(ManifestRejectionReason.KeyRevoked));
        Assert.That((await this.StateAsync().ConfigureAwait(false)).LastSequence, Is.EqualTo(20));

        // The revocation stays in force when the old keys come back.
        this._engine.Cdn.Add(CdnKeys, new KeysBuilder().BuildEnvelope());
        error = Assert.ThrowsAsync<ManifestUnavailableException>(this.GetAsync)!;
        Assert.That(Reasons(error), Does.Contain(ManifestRejectionReason.KeyRevoked));
    }

    /// <summary>A keys document of one byte over 64 KB is rejected.</summary>
    [Test]
    public void OversizedKeysAreRejected()
    {
        this._engine.Cdn.Add(CdnKeys, new byte[(64 * 1024) + 1]);

        var error = Assert.ThrowsAsync<ManifestUnavailableException>(this.GetAsync)!;

        Assert.That(
            error.Attempts.Select(attempt => (attempt.Error as KeysRejectedException)?.Reason),
            Does.Contain(KeysRejectionReason.EnvelopeTooLarge));
        Assert.That(File.Exists(this._engine.Layout.KeysCachePath), Is.False);
    }

    /// <summary>An expired cached copy is not used.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ExpiredCachedKeysAreNotUsedAsync()
    {
        this.Serve(CdnManifest, 20);
        await this.GetAsync().ConfigureAwait(false);
        this._engine.Cdn.Remove(CdnKeys);
        this._engine.Time.Advance(TimeSpan.FromDays(400));

        Assert.That(this.GetAsync, Throws.TypeOf<ManifestUnavailableException>());
    }

    /// <summary>A changed cached copy is not used.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ChangedCachedKeysAreNotUsedAsync()
    {
        this.Serve(CdnManifest, 20);
        await this.GetAsync().ConfigureAwait(false);
        this._engine.Cdn.Remove(CdnKeys);
        await File.WriteAllTextAsync(this._engine.Layout.KeysCachePath, "changed").ConfigureAwait(false);

        Assert.That(this.GetAsync, Throws.TypeOf<ManifestUnavailableException>());
    }

    /// <summary>Up to three redirections to allowed hosts are followed.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FollowsThreeRedirectionsAsync()
    {
        this.Serve("end.json", 20);
        this.Chain(CdnManifest, "hop1", "hop2", "end.json");

        Assert.That((await this.GetAsync().ConfigureAwait(false)).Manifest.Sequence, Is.EqualTo(20));
    }

    /// <summary>A chain of four redirections is cut.</summary>
    [Test]
    public void RefusesFourRedirections()
    {
        this.Serve("end.json", 20);
        this.Chain(CdnManifest, "hop1", "hop2", "hop3", "end.json");

        var error = Assert.ThrowsAsync<ManifestUnavailableException>(this.GetAsync)!;

        Assert.That(error.Attempts[0].Failure, Is.EqualTo(ManifestFetchFailure.HttpStatus));
        Assert.That(this._engine.Cdn.Requests.Select(request => request.Path), Does.Not.Contain("end.json"));
    }

    /// <summary>A relative redirection stays on the host.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FollowsARelativeRedirectionAsync()
    {
        this.Serve("manifests/moved.json", 20);
        this._engine.Cdn.Handle(CdnManifest, context =>
        {
            context.Response.StatusCode = StatusCodes.Status307TemporaryRedirect;
            context.Response.Headers.Location = "moved.json";
            return Task.CompletedTask;
        });

        Assert.That((await this.GetAsync().ConfigureAwait(false)).Manifest.Sequence, Is.EqualTo(20));
    }

    /// <summary>A redirection to another host is not followed.</summary>
    [Test]
    public void RefusesARedirectionToAnotherHost()
    {
        this._engine.Cdn.Redirect(CdnManifest, new Uri("https://evil.invalid/stable.json"));
        using var recorder = new RecordingHandler(LauncherHttp());
        using var client = new HttpClient(recorder);

        var error = Assert.ThrowsAsync<ManifestUnavailableException>(
            async () => await this._engine.Provider(client: client).GetLatestAsync(CancellationToken.None).ConfigureAwait(false))!;

        Assert.That(error.Attempts[0].Failure, Is.EqualTo(ManifestFetchFailure.HostNotAllowed));
        Assert.That(recorder.Urls.Select(url => url.Host), Has.None.EqualTo("evil.invalid"));
    }

    /// <summary>A client which follows redirections by itself is noticed.</summary>
    [Test]
    public void RefusesAClientWhichFollowsRedirectionsItself()
    {
        this.Serve("end.json", 20);
        this._engine.Cdn.Redirect(CdnManifest, this._engine.Cdn.UrlOf("end.json"));
        using var client = new HttpClient();

        var error = Assert.ThrowsAsync<ManifestUnavailableException>(
            async () => await this._engine.Provider(client: client).GetLatestAsync(CancellationToken.None).ConfigureAwait(false))!;

        Assert.That(error.Attempts[0].Failure, Is.EqualTo(ManifestFetchFailure.HostNotAllowed));
    }

    /// <summary>The keys copy is not written through a junction.</summary>
    [Test]
    public void KeysAreNotCachedThroughAJunction()
    {
        var outside = Path.Combine(this._engine.Install.Root, "outside");
        Directory.Delete(this._engine.Layout.StateDirectory, recursive: true);
        Junction.Create(this._engine.Layout.StateDirectory, outside);

        Assert.That(this.GetAsync, Throws.InstanceOf<IOException>());
        Assert.That(Directory.EnumerateFileSystemEntries(outside), Is.Empty);
    }

    private static SocketsHttpHandler LauncherHttp() => Core.Transfer.LauncherHttp.CreateHandler(new TransferOptions());

    private static List<ManifestRejectionReason> Reasons(ManifestUnavailableException exception)
        => exception.Attempts.Select(attempt => attempt.Error).OfType<ManifestRejectedException>().Select(error => error.Reason).ToList();

    private void Serve(string path, long sequence)
    {
        var builder = new ManifestBuilder { Sequence = sequence };
        builder.BaseUrls.Clear();
        builder.BaseUrls.Add(this._engine.Cdn.UrlOf("packs/").AbsoluteUri);
        this._engine.Cdn.Add(path, builder.BuildEnvelope());
    }

    private void Chain(params string[] paths)
    {
        for (var position = 0; position < paths.Length - 1; position++)
        {
            this._engine.Cdn.Redirect(paths[position], this._engine.Cdn.UrlOf(paths[position + 1]));
        }
    }

    private async Task<VerifiedManifest> GetAsync() => await this._engine.Provider().GetLatestAsync(CancellationToken.None).ConfigureAwait(false);

    private async Task<LauncherState> StateAsync() => await this._engine.StateStore.LoadAsync(CancellationToken.None).ConfigureAwait(false);
}
