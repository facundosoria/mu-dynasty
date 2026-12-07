// <copyright file="PublishArguments.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Commands;

/// <summary>The options of <c>mud-publish publish</c>.</summary>
internal sealed record PublishArguments
{
    /// <summary>Gets the version folder.</summary>
    public required string Source { get; init; }

    /// <summary>Gets the site folder.</summary>
    public required string Store { get; init; }

    /// <summary>Gets the channel.</summary>
    public required string Channel { get; init; }

    /// <summary>Gets the client version.</summary>
    public required string Version { get; init; }

    /// <summary>Gets the key file of the channel.</summary>
    public required string Key { get; init; }

    /// <summary>Gets the id of the channel key.</summary>
    public required string KeyId { get; init; }

    /// <summary>Gets the key file of the executables.</summary>
    public required string ExecKey { get; init; }

    /// <summary>Gets the id of the executables key.</summary>
    public required string ExecKeyId { get; init; }

    /// <summary>Gets the game server host.</summary>
    public required string ServerHost { get; init; }

    /// <summary>Gets the game server port.</summary>
    public required int ServerPort { get; init; }

    /// <summary>Gets the addresses of the packs.</summary>
    public required IReadOnlyList<string> BaseUrls { get; init; }

    /// <summary>Gets the rules file.</summary>
    public string? Rules { get; init; }

    /// <summary>Gets the root keys file.</summary>
    public string? Roots { get; init; }

    /// <summary>Gets the release register folder.</summary>
    public string? Releases { get; init; }

    /// <summary>Gets the repository which holds the release tags.</summary>
    public string? Repository { get; init; }

    /// <summary>Gets the days until the manifest expires.</summary>
    public int ExpiresInDays { get; init; } = PublishCommand.DefaultExpirationDays;

    /// <summary>Gets the oldest accepted launcher.</summary>
    public string? MinLauncherVersion { get; init; }

    /// <summary>Gets the protocol version of the client.</summary>
    public string? ProtocolVersion { get; init; }

    /// <summary>Gets the launcher release version.</summary>
    public string? LauncherVersion { get; init; }

    /// <summary>Gets the launcher feed.</summary>
    public string? LauncherFeed { get; init; }

    /// <summary>Gets the launcher package hash.</summary>
    public string? LauncherPackageSha256 { get; init; }

    /// <summary>Gets the ZIP to build.</summary>
    public string? FullPackage { get; init; }

    /// <summary>Gets an existing ZIP of this version.</summary>
    public string? FullPackageFile { get; init; }

    /// <summary>Gets the public address of the ZIP.</summary>
    public string? FullPackageUrl { get; init; }

    /// <summary>Gets a value indicating whether a development build may go to the test channel.</summary>
    public bool AllowTestBuild { get; init; }

    /// <summary>Gets a value indicating whether unsigned executables may go to the test channel.</summary>
    public bool AllowUnsignedExecutables { get; init; }

    /// <summary>Gets a value indicating whether a manifest which is no longer accepted is ignored.</summary>
    public bool DiscardPrevious { get; init; }

    /// <summary>Gets a value indicating whether nothing is written.</summary>
    public bool DryRun { get; init; }
}
