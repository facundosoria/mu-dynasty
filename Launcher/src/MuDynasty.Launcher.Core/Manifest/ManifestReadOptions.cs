// <copyright file="ManifestReadOptions.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>What the reader expects from a manifest.</summary>
/// <param name="ExpectedChannel">The channel which the launcher follows.</param>
/// <param name="MinimumSequence">The lowest accepted sequence.</param>
/// <param name="Now">The current time.</param>
/// <param name="ClockSkewTolerance">How wrong the clock may be; the launcher uses 24 hours.</param>
public sealed record ManifestReadOptions(
    ManifestChannel ExpectedChannel,
    long MinimumSequence,
    DateTimeOffset Now,
    TimeSpan ClockSkewTolerance);
