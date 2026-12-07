// <copyright file="SelfUpdateAttackTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Attacks;

using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MuDynasty.Launcher.App.Tests.Updates;
using MuDynasty.Launcher.App.Updates;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.DependencyInjection;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.SelfUpdate;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Transfer;
using MuDynasty.Launcher.Core.Workflow;
using MuDynasty.Launcher.TestKit;

/// <summary>
/// A14 and the second half of A17: updates of the launcher itself. The launcher is composed as the application does
/// it, against a fake CDN with signed documents and a local feed of Velopack; only the restart is recorded.
/// </summary>
[TestFixture]
[Category("Attack")]
[Category("Slow")]
[Platform("Win")]
[SuppressMessage("Design", "CA1001", Justification = "The tear down disposes the fields.")]
public class SelfUpdateAttackTests
{
    private const string Installed = "1.0.0";
    private const string Next = "1.0.1";
    private const string Ahead = "2.0.0";
    private const string FeedHost = "github.invalid";
    private const string PackageName = LocalFeed.AppId + "-" + Next + "-full.nupkg";
    private const int CertificateHeaderLength = 8;
    private const int RevocationUnknown = unchecked((int)0x80092012);
    private const int RevocationOffline = unchecked((int)0x80092013);
    private const int RevocationFailure = unchecked((int)0x800B010E);

    private static readonly byte[] Genuine = LocalFeed.LauncherPackage("genuine");
    private static readonly byte[] Evil = LocalFeed.LauncherPackage("evil!!!");

    private FakeCdnServer _cdn = null!;
    private TempInstall _install = null!;
    private LocalFeed _feed = null!;
    private RecordingLogger _log = null!;
    private List<byte[]> _applied = null!;
    private int _feedsOpened;
    private ServiceProvider? _services;

    // The .NET host carries an embedded signature of Microsoft.
    private static string SignedProgram => Path.GetFullPath(
        Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", "dotnet.exe"));

    /// <summary>Starts the server of the manifests and an empty feed.</summary>
    /// <returns>The task.</returns>
    [SetUp]
    public async Task SetUpAsync()
    {
        this._cdn = await FakeCdnServer.StartAsync().ConfigureAwait(false);
        this._cdn.Add("manifests/keys.json", new KeysBuilder().BuildEnvelope());
        this._install = new TempInstall();
        this._feed = new LocalFeed();
        this._log = new RecordingLogger();
        this._applied = [];
        this._feedsOpened = 0;
    }

    /// <summary>Removes them.</summary>
    /// <returns>The task.</returns>
    [TearDown]
    public async Task TearDownAsync()
    {
        if (this._services is not null)
        {
            await this._services.DisposeAsync().ConfigureAwait(false);
            this._services = null;
        }

        await this._cdn.DisposeAsync().ConfigureAwait(false);
        this._feed.Dispose();
        this._install.Dispose();
    }

    /// <summary>The control of A14: the package of the signed manifest is applied.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A14ControlThePackageOfTheManifestIsAppliedAsync()
    {
        this._feed.Publish(Next, Genuine);
        this.Publish(Release(Genuine));

        var status = await this.UpdateAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Restarting));
            Assert.That(this._applied, Is.EqualTo(new[] { Genuine }));
        });
    }

    /// <summary>A14: a package whose hash differs from the one of the signed manifest is not even downloaded.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A14AnUpdatePackageWithAnotherHashIsNotAppliedAsync()
    {
        this._feed.Publish(Next, Evil);
        this.Publish(Release(Genuine));

        var status = await this.UpdateAsync().ConfigureAwait(false);

        this.AssertRefused(status, nameof(LauncherUpdateDecision.RejectedHashMismatch));
    }

    /// <summary>A14: a feed which announces the hash of the manifest and delivers other bytes changes nothing.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A14OtherBytesBehindTheHashOfTheManifestAreNotAppliedAsync()
    {
        this._feed.Publish(Next, Evil, announced: Genuine);
        this.Publish(Release(Genuine));

        var status = await this.UpdateAsync().ConfigureAwait(false);

        this.AssertRefused(status, "differs from the manifest");
    }

    /// <summary>
    /// A14: a package which was planted among the downloaded ones is never applied, neither when the feed delivers
    /// the right bytes nor when it delivers the planted ones.
    /// </summary>
    /// <param name="evilFeed">Whether the feed delivers other bytes behind the right hash.</param>
    /// <returns>The task.</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task A14APlantedPackageIsNotAppliedAsync(bool evilFeed)
    {
        this._feed.Publish(Next, evilFeed ? Evil : Genuine, announced: Genuine);
        await File.WriteAllBytesAsync(Path.Combine(this._feed.PackagesFolder, PackageName), Evil).ConfigureAwait(false);
        this.Publish(Release(Genuine));

        var status = await this.UpdateAsync().ConfigureAwait(false);

        if (evilFeed)
        {
            this.AssertRefused(status, "differs from the manifest");
        }
        else
        {
            Assert.Multiple(() =>
            {
                Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Restarting));
                Assert.That(this._applied, Is.EqualTo(new[] { Genuine }), "the planted package was replaced");
            });
        }
    }

    /// <summary>A14: a newer release of the feed which the manifest does not name is not applied.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A14ANewerReleaseWhichTheManifestDoesNotNameIsNotAppliedAsync()
    {
        this._feed.Publish(Ahead, Evil);
        this.Publish(Release(Genuine));

        var status = await this.UpdateAsync().ConfigureAwait(false);

        this.AssertRefused(status, nameof(LauncherUpdateDecision.RejectedVersionMismatch));
    }

    /// <summary>
    /// A14: a feed which is ahead of the manifest neither chooses what runs nor blocks the release of the manifest.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A14AFeedAheadOfTheManifestGivesOnlyTheNamedReleaseAsync()
    {
        this._feed.Publish(Next, Genuine);
        this._feed.Publish(Ahead, Evil);
        this.Publish(Release(Genuine));

        var status = await this.UpdateAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Restarting));
            Assert.That(this._applied, Is.EqualTo(new[] { Genuine }));
        });
    }

    /// <summary>
    /// A14 without a click of the player: neither the update at rest nor the button of a launcher which is too old
    /// applies a package with another hash.
    /// </summary>
    /// <param name="required">Whether the manifest requires the newer launcher.</param>
    /// <param name="otherBytes">Whether the feed lies about the hash, otherwise it gives the hash of its bytes.</param>
    /// <returns>The task.</returns>
    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task A14TheLauncherAppliesNoOtherPackageByItselfNorByItsButtonAsync(bool required, bool otherBytes)
    {
        this._feed.Publish(Next, Evil, announced: otherBytes ? Genuine : Evil);
        var builder = Release(Genuine);
        builder.MinLauncherVersion = required ? Next : "0.1.0";
        this.Publish(builder);

        var phase = await this.RunWorkflowAsync(required).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(phase, Is.EqualTo(required ? LauncherPhase.LauncherOutdated : LauncherPhase.NotInstalled));
            Assert.That(this._applied, Is.Empty);
            Assert.That(this._feed.DownloadedFiles(), Has.None.EndsWith(".nupkg"));
            Assert.That(this._log.Warnings, Is.Not.Empty);
        });
    }

    /// <summary>The control of the previous test: the same two ways apply the package of the manifest.</summary>
    /// <param name="required">Whether the manifest requires the newer launcher.</param>
    /// <returns>The task.</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task A14ControlTheLauncherAppliesThePackageOfTheManifestAsync(bool required)
    {
        this._feed.Publish(Next, Genuine);
        var builder = Release(Genuine);
        builder.MinLauncherVersion = required ? Next : "0.1.0";
        this.Publish(builder);

        await this.RunWorkflowAsync(required).ConfigureAwait(false);

        Assert.That(this._applied, Is.EqualTo(new[] { Genuine }));
    }

    /// <summary>
    /// A17: the publishing key alone, or both publishing keys, sign a manifest which names another launcher package.
    /// The manifest is refused, so the launcher neither opens the feed nor changes.
    /// </summary>
    /// <param name="twoClientKeys">Whether the second publishing key signs too.</param>
    /// <returns>The task.</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task A17AClientOnlyManifestWithAnotherLauncherBlockUpdatesNothingAsync(bool twoClientKeys)
    {
        this._feed.Publish(Next, Evil);
        this.Publish(new ManifestBuilder());
        var services = this.Compose([]);
        var manifests = services.GetRequiredService<IManifestProvider>();
        await manifests.GetLatestAsync(CancellationToken.None).ConfigureAwait(false);

        var stolen = Release(Evil);
        stolen.Sequence++;
        TestKey[] signers = twoClientKeys ? [TestKeys.PubStable, TestKeys.PubStableNext] : [TestKeys.PubStable];
        this.Publish(stolen, signers);

        var refusal = Assert.ThrowsAsync<ManifestUnavailableException>(
            async () => await manifests.GetLatestAsync(CancellationToken.None).ConfigureAwait(false));
        var status = await services.GetRequiredService<ILauncherSelfUpdater>()
            .UpdateAsync(CancellationToken.None).ConfigureAwait(false);
        var phase = await this.RunWorkflowAsync(required: false).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(
                refusal!.Attempts.Select(attempt => (attempt.Error as ManifestRejectedException)?.Reason),
                Does.Contain(ManifestRejectionReason.KeyMissingRole));
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Failed));
            Assert.That(phase, Is.EqualTo(LauncherPhase.Error));
            Assert.That(this._feedsOpened, Is.Zero, "the feed of a refused manifest is never asked");
            Assert.That(this._applied, Is.Empty);
            Assert.That(this._feed.DownloadedFiles(), Is.Empty);
        });
    }

    /// <summary>The control of the previous test: with the launcher role the same block is applied.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A17ControlTheSameBlockWithTheLauncherRoleIsAppliedAsync()
    {
        this._feed.Publish(Next, Evil);
        this.Publish(Release(Evil));

        var status = await this.UpdateAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Restarting));
            Assert.That(this._applied, Is.EqualTo(new[] { Evil }));
        });
    }

    /// <summary>
    /// A17: even a correctly signed manifest does not bring in a package whose program lacks the signature of the
    /// pinned publisher. The verification is the one of Windows.
    /// </summary>
    /// <param name="signedBySomebodyElse">Whether the program carries a real signature of another publisher.</param>
    /// <returns>The task.</returns>
    [TestCase(false)]
    [TestCase(true)]
    public async Task A17APackageWithoutThePinnedPublisherIsNotAppliedAsync(bool signedBySomebodyElse)
    {
        var program = signedBySomebodyElse
            ? await File.ReadAllBytesAsync(SignedProgram).ConfigureAwait(false)
            : "MZ unsigned"u8.ToArray();
        var package = LocalFeed.Package(("lib/app/" + PackagePublisherCheck.MainExecutable, program));
        this._feed.Publish(Next, package);
        this.Publish(Release(package));
        if (signedBySomebodyElse)
        {
            RequireCachedRevocation();
        }

        var status = await this.UpdateAsync(new PinnedPublisher("MU Dynasty Test", new string('a', 64))).ConfigureAwait(false);

        this.AssertRefused(
            status,
            signedBySomebodyElse ? nameof(AuthenticodeResult.WrongPublisher) : nameof(AuthenticodeResult.NotSigned));
    }

    /// <summary>The control of the previous test: with its own publisher pinned the signed program is applied.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task A17ControlAPackageOfThePinnedPublisherIsAppliedAsync()
    {
        RequireCachedRevocation();
        var program = await File.ReadAllBytesAsync(SignedProgram).ConfigureAwait(false);
        var package = LocalFeed.Package(("lib/app/" + PackagePublisherCheck.MainExecutable, program));
        this._feed.Publish(Next, package);
        this.Publish(Release(package));

        var status = await this.UpdateAsync(PublisherOf(SignedProgram)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Restarting));
            Assert.That(this._applied, Is.EqualTo(new[] { package }));
        });
    }

    // Without cached revocation data every signature is refused, which would say nothing about the publisher.
    private static void RequireCachedRevocation()
    {
        using var file = File.OpenHandle(SignedProgram);
        var (_, status) = new AuthenticodeVerifier(cacheOnly: true).Check(file, SignedProgram, [PublisherOf(SignedProgram)]);
        if (status is RevocationUnknown or RevocationOffline or RevocationFailure)
        {
            Assert.Ignore("This computer has no cached revocation data for the certificate of the .NET host.");
        }
    }

    // Read without the code under test, from the PKCS #7 block which the file carries.
    private static PinnedPublisher PublisherOf(string path)
    {
        var certificates = new X509Certificate2Collection();
#pragma warning disable SYSLIB0057 // No other API reads the certificates of a signed file.
        certificates.Import(ReadSignatureBlock(path));
        using var signer = new X509Certificate2(X509Certificate.CreateFromSignedFile(path));
#pragma warning restore SYSLIB0057
        var issuer = certificates.Single(certificate => certificate.SubjectName.RawData.SequenceEqual(signer.IssuerName.RawData));
        return new PinnedPublisher(
            signer.GetNameInfo(X509NameType.SimpleName, forIssuer: false),
            issuer.GetCertHashString(HashAlgorithmName.SHA256));
    }

    private static byte[] ReadSignatureBlock(string path)
    {
        using var reader = new PEReader(File.OpenRead(path));
        var table = reader.PEHeaders.PEHeader!.CertificateTableDirectory;

        // The only directory whose address is a position in the file. It starts with the header of WIN_CERTIFICATE.
        return File.ReadAllBytes(path)
            .AsSpan(table.RelativeVirtualAddress + CertificateHeaderLength, table.Size - CertificateHeaderLength)
            .ToArray();
    }

    // A manifest which names the next launcher with the hash of a package.
    private static ManifestBuilder Release(byte[] package)
        => new ManifestBuilder().WithLauncher(Next, packageSha256: Convert.ToHexStringLower(SHA256.HashData(package)));

    private void Publish(ManifestBuilder builder, params TestKey[] signers)
    {
        builder.BaseUrls.Clear();
        builder.BaseUrls.Add(this._cdn.UrlOf("packs/").AbsoluteUri);
        this._cdn.AddPacks(builder.BuildPacks());
        this._cdn.Add("manifests/stable.json", builder.BuildEnvelope(signers));
    }

    // The engine and the self update, registered in the order of the application.
    private ServiceProvider Compose(IReadOnlyList<PinnedPublisher> publishers)
    {
        var options = new LauncherCoreOptions(
            new LauncherEndpoints(
                [this._cdn.UrlOf("manifests/{channel}.json")],
                null,
                new HashSet<string>(StringComparer.OrdinalIgnoreCase) { FeedHost },
                AllowLoopbackHttp: true),
            new TransferOptions(RequestTimeout: TimeSpan.FromSeconds(10), AttemptsPerMirror: 1),
            new LauncherLimits(),
            ManifestChannel.Stable,
            this._install.Layout.Root,
            0,
            new Version(1, 0, 0),
            [this._cdn.UrlOf("manifests/keys.json")],
            0,
            publishers);
        var engines = new Mock<IUpdateEngineFactory>();
        engines.Setup(factory => factory.Create(It.IsAny<Uri>(), It.IsAny<string>(), It.IsAny<IBandwidthLimiter?>()))
            .Returns((Uri _, string version, IBandwidthLimiter? _) =>
            {
                this._feedsOpened++;
                return new RecordingEngine(this._feed, this._feed.Engine(Installed, version), this._applied);
            });
        var services = new ServiceCollection();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<ILogger<VelopackLauncherUpdater>>(this._log);
        services.AddSingleton<TimeProvider>(new FixedTimeProvider());
        services.AddSingleton(TestKeys.RootRing);
        services.AddSingleton<IAuthenticodeVerifier>(new AuthenticodeVerifier(cacheOnly: true));
        services.AddSingleton(engines.Object);
        services.AddSingleton(Mock.Of<IUpdateNotifier>());
        services.AddLauncherCore(options);
        services.AddLauncherSelfUpdate([], debugBuild: false);
        this._services = services.BuildServiceProvider();
        return this._services;
    }

    private Task<LauncherUpdateStatus> UpdateAsync(params PinnedPublisher[] publishers)
        => this.Compose(publishers).GetRequiredService<ILauncherSelfUpdater>().UpdateAsync(CancellationToken.None);

    // Starts the launcher and, if asked, presses its button; returns the phase at rest after the start.
    private async Task<LauncherPhase> RunWorkflowAsync(bool required)
    {
        var services = this._services ?? this.Compose([]);
        var workflow = (SelfUpdatingWorkflow)services.GetRequiredService<ILauncherWorkflow>();
        await workflow.StartAsync(CancellationToken.None).ConfigureAwait(false);
#pragma warning disable VSTHRD003 // The update which the workflow started by itself.
        await workflow.OptionalUpdate.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
#pragma warning restore VSTHRD003
        var phase = workflow.Current.Phase;
        if (required)
        {
            Assert.That(workflow.Current.Action, Is.EqualTo(PrimaryAction.UpdateLauncher));
            await workflow.ExecutePrimaryActionAsync(CancellationToken.None).ConfigureAwait(false);
        }

        return phase;
    }

    private void AssertRefused(LauncherUpdateStatus status, string reason)
        => Assert.Multiple(() =>
        {
            Assert.That(status, Is.EqualTo(LauncherUpdateStatus.Rejected));
            Assert.That(this._applied, Is.Empty);
            Assert.That(
                this._feed.DownloadedFiles().Select(name => File.ReadAllBytes(Path.Combine(this._feed.PackagesFolder, name))),
                Is.Empty,
                "no package stays behind");
            Assert.That(this._log.Warnings, Has.Some.Contains(reason));
        });

    // The real updater would end the test process to restart. It keeps the bytes which would have been applied.
    private sealed class RecordingEngine(LocalFeed feed, IUpdateEngine inner, List<byte[]> applied) : IUpdateEngine
    {
        public bool IsInstalled => inner.IsInstalled;

        public Task<UpdateOffer?> CheckAsync(CancellationToken cancellationToken) => inner.CheckAsync(cancellationToken);

        public Task DownloadAsync(Func<string, CancellationToken, Task> verify, CancellationToken cancellationToken)
            => inner.DownloadAsync(verify, cancellationToken);

        public Task RecheckAsync(Func<string, CancellationToken, Task> verify, CancellationToken cancellationToken)
            => inner.RecheckAsync(verify, cancellationToken);

        public void ApplyAndRestart(IReadOnlyList<string> restartArguments)
            => applied.Add(File.ReadAllBytes(Path.Combine(feed.PackagesFolder, feed.DownloadedFiles().Single())));
    }

    private sealed class RecordingLogger : ILogger<VelopackLauncherUpdater>
    {
        public List<string> Warnings { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel >= LogLevel.Warning)
            {
                this.Warnings.Add(formatter(state, exception) + exception);
            }
        }
    }
}
