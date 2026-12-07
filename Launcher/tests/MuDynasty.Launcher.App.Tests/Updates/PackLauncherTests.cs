// <copyright file="PackLauncherTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Updates;

using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using MuDynasty.Launcher.App.Updates;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.SelfUpdate;
using MuDynasty.Launcher.TestKit;

/// <summary>
/// Packs two real versions with <c>Pack-Launcher.ps1</c> and updates from that folder. It publishes the launcher
/// twice and needs the packages of nuget.org (the vpk tool and the Windows runtime), so it only runs on request.
/// </summary>
[TestFixture]
[Explicit("Publishes and packs the launcher twice.")]
[Category("Slow")]
[Category("Online")]
public class PackLauncherTests
{
    // Debug packages: a Release one is only packed once the production values are filled in.
    private const string PackId = "MuDynastyLauncherDev";

    /// <summary>The packages of the script update an installation, and only with the hash of the manifest.</summary>
    [Test]
    public async Task ThePackagesOfTheScriptAreAnUpdateAsync()
    {
        using var feed = new LocalFeed();
        await PackAsync("1.0.0", feed.Folder).ConfigureAwait(false);
        await PackAsync("1.0.1", feed.Folder).ConfigureAwait(false);
        var package = Path.Combine(feed.Folder, $"{PackId}-1.0.1-full.nupkg");
        var hash = Sha256Hash.FromBytes(SHA256.HashData(await File.ReadAllBytesAsync(package).ConfigureAwait(false)));

        var engine = feed.Engine("1.0.0", "1.0.1");
        var offer = await engine.CheckAsync(CancellationToken.None).ConfigureAwait(false);
        var candidate = new LauncherUpdateCandidate(offer!.Version, Sha256Hash.Parse(offer.FullPackageSha256!.ToLowerInvariant()));
        var publisher = new PinnedPublisher("MU Dynasty Test", new string('0', 64));

        Assert.Multiple(() =>
        {
            Assert.That(offer.Version, Is.EqualTo("1.0.1"));
            Assert.That(Decide(candidate, hash), Is.EqualTo(LauncherUpdateDecision.Apply));
            Assert.That(Decide(candidate, Sha256Hash.FromBytes(new byte[Sha256Hash.Length])), Is.EqualTo(LauncherUpdateDecision.RejectedHashMismatch));
            Assert.That(Directory.GetFiles(feed.Folder, "*delta*"), Is.Empty);
            Assert.That(Directory.GetFiles(feed.Folder, "*Setup.exe"), Has.Length.EqualTo(1));
        });

        using (var archive = await ZipFile.OpenReadAsync(package).ConfigureAwait(false))
        {
            var names = archive.Entries.Select(entry => entry.FullName).ToList();

            // A folder, not one file which unpacks itself: the assemblies and the runtime lie beside the program.
            Assert.That(names, Does.Contain("lib/app/" + PackagePublisherCheck.MainExecutable));
            Assert.That(names, Does.Contain("lib/app/" + PackagePublisherCheck.UpdaterExecutable));
            Assert.That(names, Does.Contain("lib/app/MuDynasty.Launcher.App.dll"));
            Assert.That(names, Does.Contain("lib/app/coreclr.dll"));
        }

        // Without a certificate the packages are unsigned, which a pinned publisher refuses (A17).
        var check = new PackagePublisherCheck(new AuthenticodeVerifier(cacheOnly: true));
        Assert.That(
            async () => await engine.DownloadAsync(
                (file, token) => check.VerifyAsync(file, [publisher], token), CancellationToken.None).ConfigureAwait(false),
            Throws.InstanceOf<LauncherPackageRejectedException>());

        await engine.DownloadAsync((_, _) => Task.CompletedTask, CancellationToken.None).ConfigureAwait(false);
        Assert.That(feed.DownloadedFiles(), Is.EqualTo(new[] { Path.GetFileName(package) }));
    }

    private static LauncherUpdateDecision Decide(LauncherUpdateCandidate candidate, Sha256Hash named)
    {
        var manifest = new ManifestBuilder()
            .AddFile("Main.exe", "MZ game"u8.ToArray(), FileKind.Executable)
            .WithLauncher("1.0.1", packageSha256: named.ToString())
            .BuildVerified();
        return new LauncherUpdateGate().Decide(new Version(1, 0, 0), candidate, manifest);
    }

    private static async Task PackAsync(string version, string output)
    {
        var start = new ProcessStartInfo("powershell.exe") { UseShellExecute = false };
        var script = Path.Combine(RepositoryPaths.LauncherRoot, "packaging", "Pack-Launcher.ps1");
        foreach (var argument in new[]
        {
            "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", script, "-Version", version, "-OutputDirectory", output,
            "-Configuration", "Debug",
        })
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        await process.WaitForExitAsync().ConfigureAwait(false);
        Assert.That(process.ExitCode, Is.Zero, "Pack-Launcher.ps1 " + version);
    }
}
