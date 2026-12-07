// <copyright file="AppEnvironment.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Composition;

using MuDynasty.Launcher.Core.Security;

/// <summary>What the composition takes from the build and the computer, so that tests can replace it.</summary>
/// <param name="DebugBuild">Whether options for developers are accepted.</param>
/// <param name="LocalApplicationData">The local application data folder of the player.</param>
internal sealed record AppEnvironment(bool DebugBuild, string LocalApplicationData)
{
    /// <summary>Gets the environment of this build on this computer.</summary>
    public static AppEnvironment Current => new(
#if DEBUG
        true,
#else
        false,
#endif
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));

    /// <summary>Gets the built-in GitHub account of the launcher releases. A Release build needs a real one.</summary>
    public string ReleasesOwner { get; init; } = LauncherDefaults.ReleasesOwner;

    /// <summary>Gets a value indicating whether root keys are built in. A Release build needs them.</summary>
    public bool HasRootKeys { get; init; } = TrustedKeyRing.Production.Keys.Count > 0;
}
