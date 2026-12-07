// <copyright file="LauncherUpdateGate.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.SelfUpdate;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>
/// Accepts a launcher update only if it is the release of the signed manifest (ADR-L010). The manifest was
/// accepted with a signature of the launcher role, so the feed alone can never choose what runs.
/// </summary>
/// <remarks>The rules, in this order:
/// <list type="number">
/// <item><description>Without a launcher block nothing is applied: <c>UpToDate</c> if nothing is offered,
/// otherwise <c>RejectedNotInManifest</c>.</description></item>
/// <item><description>A manifest which does not name a version newer than the running one: <c>UpToDate</c>, whatever
/// is offered. There are no downgrades.</description></item>
/// <item><description>The feed lacks the newer version of the manifest (nothing is offered), or offers a version
/// which is not written exactly like it: <c>RejectedVersionMismatch</c>.</description></item>
/// <item><description>Another package hash: <c>RejectedHashMismatch</c>.</description></item>
/// <item><description>Otherwise <c>Apply</c>.</description></item>
/// </list>
/// Every newer release of the manifest is applied, whether <c>minLauncherVersion</c> requires it or not; when it
/// is applied is the business of the caller.
/// </remarks>
public sealed class LauncherUpdateGate : ILauncherUpdateGate
{
    /// <inheritdoc />
    public LauncherUpdateDecision Decide(Version current, LauncherUpdateCandidate? candidate, VerifiedManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(manifest);
        var running = Normalize(current);
        var release = manifest.Manifest.Launcher;
        if (release is null)
        {
            return candidate is null ? LauncherUpdateDecision.UpToDate : LauncherUpdateDecision.RejectedNotInManifest;
        }

        if (!IsNewer(release.Version, running))
        {
            return LauncherUpdateDecision.UpToDate;
        }

        if (candidate is null || !string.Equals(candidate.Version, release.Version, StringComparison.Ordinal))
        {
            return LauncherUpdateDecision.RejectedVersionMismatch;
        }

        return candidate.FullPackageSha256.Equals(release.PackageSha256)
            ? LauncherUpdateDecision.Apply
            : LauncherUpdateDecision.RejectedHashMismatch;
    }

    private static Version Normalize(Version version)
        => new(version.Major, version.Minor, Math.Max(0, version.Build));

    // Compares the three numbers; a suffix such as "-beta" does not make a version newer.
    private static bool IsNewer(string version, Version running)
    {
        var end = version.AsSpan().IndexOfAny('-', '+');
        return Version.TryParse(end < 0 ? version : version[..end], out var parsed) && Normalize(parsed) > running;
    }
}
