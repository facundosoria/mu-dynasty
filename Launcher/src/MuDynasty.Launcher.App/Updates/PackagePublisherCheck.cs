// <copyright file="PackagePublisherCheck.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using MuDynasty.Launcher.Core.Security;

/// <summary>
/// Checks the Authenticode signature of the programs of a launcher package, before anything of it runs (A17).
/// Only used when publishers are pinned.
/// </summary>
internal sealed class PackagePublisherCheck
{
    /// <summary>The program of the launcher.</summary>
    public const string MainExecutable = "MuDynasty.Launcher.App.exe";

    /// <summary>The name under which a package carries the program which Velopack installs as Update.exe.</summary>
    public const string UpdaterExecutable = "Squirrel.exe";

    private const string ProgramFolder = "lib/app/";
    private const long MaxProgramBytes = 256L * 1024 * 1024;

    private readonly IAuthenticodeVerifier _verifier;

    /// <summary>Initializes a new instance of the <see cref="PackagePublisherCheck"/> class.</summary>
    /// <param name="verifier">The verifier.</param>
    public PackagePublisherCheck(IAuthenticodeVerifier verifier)
    {
        this._verifier = verifier;
    }

    /// <summary>
    /// Verifies the main program of a package and, if the package has one, its updater, which Velopack runs too.
    /// </summary>
    /// <param name="package">The package file.</param>
    /// <param name="publishers">The accepted publishers.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    /// <exception cref="LauncherPackageRejectedException">When a program is missing or not of a pinned publisher.</exception>
    public async Task VerifyAsync(string package, IReadOnlyList<PinnedPublisher> publishers, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(publishers);
        var folder = Directory.CreateTempSubdirectory("mud-launcher-package-");
        try
        {
            var stream = new FileStream(package, FileMode.Open, FileAccess.Read, FileShare.Read);
            await using (stream.ConfigureAwait(false))
            {
                using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
                await this.VerifyEntryAsync(archive, MainExecutable, required: true, folder.FullName, publishers, cancellationToken)
                    .ConfigureAwait(false);
                await this.VerifyEntryAsync(archive, UpdaterExecutable, required: false, folder.FullName, publishers, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        catch (InvalidDataException exception)
        {
            throw new LauncherPackageRejectedException("The package cannot be read.", exception);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private async Task VerifyEntryAsync(
        ZipArchive archive,
        string name,
        bool required,
        string folder,
        IReadOnlyList<PinnedPublisher> publishers,
        CancellationToken cancellationToken)
    {
        // Two entries which differ only in case or in the kind of slash would land in the same file.
        var wanted = ProgramFolder + name;
        var entries = archive.Entries
            .Where(entry => string.Equals(entry.FullName.Replace('\\', '/'), wanted, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (entries.Count == 0 && !required)
        {
            return;
        }

        if (entries.Count != 1 || entries[0].Length > MaxProgramBytes)
        {
            throw new LauncherPackageRejectedException($"The package does not hold exactly one acceptable '{name}'.");
        }

        var path = Path.Combine(folder, name);
        var source = await entries[0].OpenAsync(cancellationToken).ConfigureAwait(false);
        await using (source.ConfigureAwait(false))
        {
            var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await using (target.ConfigureAwait(false))
            {
                await source.CopyToAsync(target, cancellationToken).ConfigureAwait(false);
            }
        }

        byte[] written;
        var again = await entries[0].OpenAsync(cancellationToken).ConfigureAwait(false);
        await using (again.ConfigureAwait(false))
        {
            written = await SHA256.HashDataAsync(again, cancellationToken).ConfigureAwait(false);
        }

        // The handle denies writing from here on, so what is verified is what the package holds.
        var held = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        await using (held.ConfigureAwait(false))
        {
            var onDisk = await SHA256.HashDataAsync(held, cancellationToken).ConfigureAwait(false);
            if (!onDisk.AsSpan().SequenceEqual(written))
            {
                throw new LauncherPackageRejectedException($"'{name}' changed while it was checked.");
            }

            var result = this._verifier.Verify(held.SafeFileHandle, path, publishers);
            if (result != AuthenticodeResult.Valid)
            {
                throw new LauncherPackageRejectedException($"'{name}' of the package is not signed by the publisher: {result}.");
            }
        }
    }
}
