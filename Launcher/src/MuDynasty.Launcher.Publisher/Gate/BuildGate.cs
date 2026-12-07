// <copyright file="BuildGate.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Gate;

using System.Text.RegularExpressions;
using MuDynasty.Launcher.Core.Manifest;

/// <summary>The publication gate: only a clean, tagged player build reaches the players.</summary>
internal static partial class BuildGate
{
    private const string PlayerPreset = "windows-x64";
    private const string PlayerConfiguration = "Release";

    /// <summary>Checks <c>build.json</c> and the tag of its commit.</summary>
    /// <param name="environment">The environment.</param>
    /// <param name="source">The version folder.</param>
    /// <param name="repository">The git repository which has the tags.</param>
    /// <param name="version">The version being published.</param>
    /// <param name="channel">The channel.</param>
    /// <param name="allowTestBuild">Whether another build may go to the test channel.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The problems which <paramref name="allowTestBuild"/> let through.</returns>
    public static async Task<IReadOnlyList<string>> CheckAsync(
        PublisherEnvironment environment,
        string source,
        string repository,
        string version,
        ManifestChannel channel,
        bool allowTestBuild,
        CancellationToken cancellationToken)
    {
        if (allowTestBuild && channel != ManifestChannel.Test)
        {
            throw PublisherException.Rejected("--allow-test-build is only accepted with --channel test.");
        }

        var info = BuildInfo.Load(source);
        var problems = new List<string>();
        if (info.Preset != PlayerPreset)
        {
            problems.Add($"The preset is '{info.Preset}', not '{PlayerPreset}'.");
        }

        if (info.Configuration != PlayerConfiguration)
        {
            problems.Add($"The configuration is '{info.Configuration}', not '{PlayerConfiguration}'.");
        }

        if (info.SourceDirty != false)
        {
            problems.Add("The build comes from a tree with uncommitted changes (sourceDirty).");
        }

        var tag = $"client-v{version}";
        if (!await HasTagAsync(environment, repository, info.SourceCommit, tag, cancellationToken).ConfigureAwait(false))
        {
            problems.Add($"The commit '{info.SourceCommit}' does not carry the tag '{tag}'.");
        }

        if (problems.Count > 0 && !allowTestBuild)
        {
            throw PublisherException.Rejected("The version is refused:\n  " + string.Join("\n  ", problems));
        }

        return problems;
    }

    private static async Task<bool> HasTagAsync(
        PublisherEnvironment environment,
        string repository,
        string? commit,
        string tag,
        CancellationToken cancellationToken)
    {
        // The commit comes from a file, so it is only passed to git when it cannot be read as an option.
        if (commit is null || !CommitPattern().IsMatch(commit))
        {
            return false;
        }

        var result = await environment.Processes
            .RunAsync("git", ["-C", repository, "tag", "--points-at", commit], environment.WorkingDirectory, cancellationToken)
            .ConfigureAwait(false);
        return result.ExitCode == 0
            && result.Output.Split('\n').Any(line => line.Trim() == tag);
    }

    [GeneratedRegex(@"^[0-9a-f]{7,64}\z")]
    private static partial Regex CommitPattern();
}
