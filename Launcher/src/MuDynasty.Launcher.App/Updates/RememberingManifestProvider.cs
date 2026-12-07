// <copyright file="RememberingManifestProvider.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Sources;

/// <summary>
/// The source of manifests of the engine, which keeps the latest verified one. The optional self update reads that
/// one instead of asking again, because asking writes the launcher state while the engine may be writing it too.
/// </summary>
internal sealed class RememberingManifestProvider : IManifestProvider
{
    private readonly IManifestProvider _inner;
    private VerifiedManifest? _latest;

    /// <summary>Initializes a new instance of the <see cref="RememberingManifestProvider"/> class.</summary>
    /// <param name="inner">The source of manifests.</param>
    public RememberingManifestProvider(IManifestProvider inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        this._inner = inner;
    }

    /// <summary>Gets the latest verified manifest, if one arrived yet.</summary>
    public VerifiedManifest? Latest => Volatile.Read(ref this._latest);

    /// <inheritdoc />
    public async ValueTask<VerifiedManifest> GetLatestAsync(CancellationToken cancellationToken)
    {
        var manifest = await this._inner.GetLatestAsync(cancellationToken).ConfigureAwait(false);
        Volatile.Write(ref this._latest, manifest);
        return manifest;
    }
}
