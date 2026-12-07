// <copyright file="IUpdateEngineFactory.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

using MuDynasty.Launcher.Core.Transfer;

/// <summary>Creates the updater for the release which the manifest names.</summary>
internal interface IUpdateEngineFactory
{
    /// <summary>Creates the updater of a feed, which only sees one version of it.</summary>
    /// <param name="feed">The feed of the manifest.</param>
    /// <param name="version">The version of the manifest.</param>
    /// <param name="limiter">The speed limit of the download; <see langword="null"/> means none.</param>
    /// <returns>The updater.</returns>
    IUpdateEngine Create(Uri feed, string version, IBandwidthLimiter? limiter);
}
