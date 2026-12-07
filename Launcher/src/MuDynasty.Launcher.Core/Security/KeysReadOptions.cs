// <copyright file="KeysReadOptions.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

/// <summary>What the reader expects from a keys document.</summary>
/// <param name="MinimumVersion">The lowest accepted version.</param>
/// <param name="Now">The current time.</param>
/// <param name="ClockSkewTolerance">How wrong the clock may be; the launcher uses 24 hours.</param>
public sealed record KeysReadOptions(long MinimumVersion, DateTimeOffset Now, TimeSpan ClockSkewTolerance);
