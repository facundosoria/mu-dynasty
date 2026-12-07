// <copyright file="FullPackageBuilder.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Packaging;

using System.IO.Compression;
using System.Security.Cryptography;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Publisher.Building;
using MuDynasty.Launcher.Publisher.Storage;

/// <summary>The ZIP with the complete client which players can download by hand.</summary>
internal static class FullPackageBuilder
{
    /// <summary>The name of the note for players inside the ZIP.</summary>
    public const string ReadmeName = "LEEME.txt";

    /// <summary>Builds the ZIP. The same input always gives the same bytes.</summary>
    /// <param name="output">The ZIP file.</param>
    /// <param name="rootFolder">The folder inside the ZIP.</param>
    /// <param name="version">The client version.</param>
    /// <param name="files">The files, ordered by path.</param>
    /// <param name="timestamp">The date of every entry.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The size and hash of the ZIP.</returns>
    public static async Task<(long Size, Sha256Hash Sha256)> BuildAsync(
        string output,
        string rootFolder,
        string version,
        IReadOnlyList<PreparedFile> files,
        DateTimeOffset timestamp,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
        var temporary = output + LocalFolderObjectStore.TemporaryExtension;
        try
        {
            var stream = new FileStream(temporary, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
            await using (stream.ConfigureAwait(false))
            {
                var archive = await ZipArchive.CreateAsync(stream, ZipArchiveMode.Create, leaveOpen: true, Encoding.UTF8, cancellationToken)
                    .ConfigureAwait(false);
                await using (archive.ConfigureAwait(false))
                {
                    var readme = Encoding.UTF8.GetBytes(ReadmeText(version, rootFolder));
                    await AddAsync(archive, $"{rootFolder}/{ReadmeName}", readme, timestamp, cancellationToken).ConfigureAwait(false);
                    foreach (var file in files)
                    {
                        var content = await file.Source.ReadAsync(cancellationToken).ConfigureAwait(false);
                        if (Hashes.Of(content) != file.Sha256)
                        {
                            throw PublisherException.Store($"{file.Path} changed while it was being published.");
                        }

                        await AddAsync(archive, $"{rootFolder}/{file.Path}", content, timestamp, cancellationToken).ConfigureAwait(false);
                    }
                }
            }

            File.Move(temporary, output, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }

        var (hash, length) = await Hashes.OfFileAsync(output, cancellationToken).ConfigureAwait(false);
        return (length, hash);
    }

    /// <summary>Checks that an existing ZIP holds exactly the files of this version.</summary>
    /// <param name="package">The ZIP file.</param>
    /// <param name="rootFolder">The folder inside the ZIP.</param>
    /// <param name="files">The files.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The size and hash of the ZIP.</returns>
    public static async Task<(long Size, Sha256Hash Sha256)> VerifyAsync(
        string package,
        string rootFolder,
        IReadOnlyList<PreparedFile> files,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(package))
        {
            throw PublisherException.Usage($"The full package does not exist: {package}");
        }

        var expected = files.ToDictionary(file => $"{rootFolder}/{file.Path}", file => file.Sha256, StringComparer.Ordinal);
        var archive = await ZipFile.OpenReadAsync(package, cancellationToken).ConfigureAwait(false);
        await using (archive.ConfigureAwait(false))
        {
            foreach (var entry in archive.Entries.Where(entry => entry.FullName != $"{rootFolder}/{ReadmeName}"))
            {
                var content = await entry.OpenAsync(cancellationToken).ConfigureAwait(false);
                await using (content.ConfigureAwait(false))
                {
                    var hash = Sha256Hash.FromBytes(await SHA256.HashDataAsync(content, cancellationToken).ConfigureAwait(false));
                    if (!expected.Remove(entry.FullName, out var wanted) || wanted != hash)
                    {
                        throw PublisherException.Rejected($"The full package holds another version: {entry.FullName}");
                    }
                }
            }
        }

        if (expected.Count > 0)
        {
            throw PublisherException.Rejected($"The full package lacks {expected.Count} files of this version.");
        }

        var (packageHash, length) = await Hashes.OfFileAsync(package, cancellationToken).ConfigureAwait(false);
        return (length, packageHash);
    }

    // Player text, so it is written in Spanish.
    private static string ReadmeText(string version, string rootFolder)
        => $"MU Dynasty {version}\r\n\r\n"
            + $"1. Extraé toda la carpeta \"{rootFolder}\" a un lugar donde puedas escribir, por ejemplo C:\\Juegos.\r\n"
            + "   No la pongas en \"Archivos de programa\".\r\n"
            + "2. Abrí Main.exe.\r\n\r\n"
            + "Recomendado: usá el launcher de MU Dynasty, que instala, actualiza y repara el juego solo.\r\n";

    private static async Task AddAsync(
        ZipArchive archive,
        string name,
        byte[] content,
        DateTimeOffset timestamp,
        CancellationToken cancellationToken)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        entry.LastWriteTime = timestamp.ToUniversalTime();
        var stream = await entry.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using (stream.ConfigureAwait(false))
        {
            await stream.WriteAsync(content, cancellationToken).ConfigureAwait(false);
        }
    }
}
