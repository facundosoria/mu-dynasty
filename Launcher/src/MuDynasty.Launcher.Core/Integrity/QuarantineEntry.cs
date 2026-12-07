// <copyright file="QuarantineEntry.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

/// <summary>An isolated file.</summary>
/// <param name="Id">The name of its quarantine folder.</param>
/// <param name="OriginalRelativePath">Where it was.</param>
/// <param name="Reason">Why it was isolated.</param>
/// <param name="MovedAt">When it was isolated.</param>
/// <param name="Size">Its size.</param>
public sealed record QuarantineEntry(string Id, string OriginalRelativePath, ExtraFileReason Reason, DateTimeOffset MovedAt, long Size);
