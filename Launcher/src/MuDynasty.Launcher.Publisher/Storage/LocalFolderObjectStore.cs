// <copyright file="LocalFolderObjectStore.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Storage;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>A store in a folder: the <c>dist</c> folder which is deployed to Cloudflare Pages.</summary>
internal sealed class LocalFolderObjectStore : IObjectStore
{
    /// <summary>The extension of files which are still being written.</summary>
    public const string TemporaryExtension = ".tmp";

    /// <summary>Initializes a new instance of the <see cref="LocalFolderObjectStore"/> class.</summary>
    /// <param name="root">The folder.</param>
    public LocalFolderObjectStore(string root)
    {
        ArgumentException.ThrowIfNullOrEmpty(root);
        this.Root = Path.GetFullPath(root);
    }

    /// <summary>Gets the folder.</summary>
    public string Root { get; }

    /// <inheritdoc />
    public ValueTask<IReadOnlySet<string>> ListKeysAsync(string prefix, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        if (Directory.Exists(this.Root))
        {
            foreach (var file in Directory.EnumerateFiles(this.Root, "*", SearchOption.AllDirectories))
            {
                var key = Path.GetRelativePath(this.Root, file).Replace(Path.DirectorySeparatorChar, '/');
                if (key.StartsWith(prefix, StringComparison.Ordinal) && !key.EndsWith(TemporaryExtension, StringComparison.Ordinal))
                {
                    keys.Add(key);
                }
            }
        }

        return ValueTask.FromResult<IReadOnlySet<string>>(keys);
    }

    /// <inheritdoc />
    public async ValueTask<byte[]?> TryGetAsync(string key, CancellationToken cancellationToken)
    {
        var path = this.PathOf(key);
        return File.Exists(path) ? await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false) : null;
    }

    /// <inheritdoc />
    public async ValueTask PutAsync(
        string key,
        Stream content,
        string contentType,
        string cacheControl,
        CancellationToken cancellationToken)
    {
        var path = this.PathOf(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + TemporaryExtension;
        try
        {
            var target = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None);
            await using (target.ConfigureAwait(false))
            {
                await content.CopyToAsync(target, cancellationToken).ConfigureAwait(false);
            }

            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    /// <inheritdoc />
    public ValueTask DeleteAsync(string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = this.PathOf(key);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return ValueTask.CompletedTask;
    }

    private string PathOf(string key) => ManifestPath.Create(key).ToFullPath(this.Root);
}
