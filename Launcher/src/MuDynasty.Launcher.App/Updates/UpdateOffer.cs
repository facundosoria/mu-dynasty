// <copyright file="UpdateOffer.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

/// <summary>The newest release which the update feed offers to this installation.</summary>
/// <param name="Version">The version, as the feed writes it.</param>
/// <param name="FullPackageSha256">The hash of the full package, in the form of the feed; it may be missing.</param>
internal sealed record UpdateOffer(string Version, string? FullPackageSha256);
