// <copyright file="ILauncherUpdateGate.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.SelfUpdate;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>Decides about launcher updates.</summary>
public interface ILauncherUpdateGate
{
    /// <summary>Pure rule: apply only what the signed manifest names, byte for byte.</summary>
    /// <param name="current">The running version.</param>
    /// <param name="candidate">The offered update, if any.</param>
    /// <param name="manifest">The verified manifest.</param>
    /// <returns>The decision.</returns>
    LauncherUpdateDecision Decide(Version current, LauncherUpdateCandidate? candidate, VerifiedManifest manifest);
}
