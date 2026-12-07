// <copyright file="TestEnvironments.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Composition;

using MuDynasty.Launcher.App.Composition;

/// <summary>The environments which the composition is tested in.</summary>
internal static class TestEnvironments
{
    /// <summary>The account of a launcher which was configured before it was built.</summary>
    public const string ReleasesOwner = "mu-test-owner";

    /// <summary>A build whose values are filled in, whatever the source holds today.</summary>
    /// <param name="debugBuild">Whether options for developers are accepted.</param>
    /// <param name="localApplicationData">The local application data folder.</param>
    /// <returns>The environment.</returns>
    public static AppEnvironment Configured(bool debugBuild, string localApplicationData)
        => new(debugBuild, localApplicationData) { ReleasesOwner = ReleasesOwner, HasRootKeys = true };
}
