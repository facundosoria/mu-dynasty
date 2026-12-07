// <copyright file="QuarantineDocument.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

/// <summary>The content of entry.json.</summary>
/// <param name="Id">The name of the quarantine folder.</param>
/// <param name="OriginalRelativePath">Where the file was.</param>
/// <param name="Reason">Why it was isolated.</param>
/// <param name="MovedAt">When it was isolated.</param>
/// <param name="Size">Its size.</param>
/// <param name="LinkTarget">Where a removed link pointed to, if it was a symbolic link or a junction.</param>
internal sealed record QuarantineDocument(
    string Id,
    string OriginalRelativePath,
    ExtraFileReason Reason,
    DateTimeOffset MovedAt,
    long Size,
    string? LinkTarget);
