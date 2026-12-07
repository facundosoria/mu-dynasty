// <copyright file="ReleaseEntry.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Releases;

/// <summary>One line of the release register.</summary>
/// <param name="Kind">"manifest" or "keys".</param>
/// <param name="Sequence">The sequence of a manifest, or the version of a keys document.</param>
/// <param name="Version">The client version of a manifest.</param>
/// <param name="EnvelopeSha256">The hash of the published file.</param>
/// <param name="PayloadSha256">The hash of the signed payload.</param>
/// <param name="KeyIds">The keys which signed.</param>
/// <param name="Date">When it was published.</param>
/// <param name="UnsignedExecutables">Whether executables without Authenticode were allowed.</param>
/// <param name="Previous">The hash of the previous line, which chains the register.</param>
internal sealed record ReleaseEntry(
    string Kind,
    long Sequence,
    string? Version,
    string EnvelopeSha256,
    string PayloadSha256,
    IReadOnlyList<string> KeyIds,
    string Date,
    bool UnsignedExecutables,
    string Previous)
{
    /// <summary>The kind of a manifest line.</summary>
    public const string ManifestKind = "manifest";

    /// <summary>The kind of a keys line.</summary>
    public const string KeysKind = "keys";
}
