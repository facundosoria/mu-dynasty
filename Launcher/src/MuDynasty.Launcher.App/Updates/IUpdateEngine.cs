// <copyright file="IUpdateEngine.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

/// <summary>What the launcher needs from the updater of Velopack for one feed.</summary>
internal interface IUpdateEngine
{
    /// <summary>Gets a value indicating whether this copy was installed and can be replaced.</summary>
    bool IsInstalled { get; }

    /// <summary>Asks the feed for the release of the manifest, if it is newer than the installed one.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The offer, or <see langword="null"/> if the feed lacks that version or it is not newer.</returns>
    Task<UpdateOffer?> CheckAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Downloads the full package of the last offer. <paramref name="verify"/> runs on the downloaded file before
    /// the updater touches its content, and again on the finished package; if it throws, nothing stays to be applied.
    /// </summary>
    /// <param name="verify">Checks a package file.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    /// <exception cref="LauncherPackageRejectedException">When the package fails a check.</exception>
    Task DownloadAsync(Func<string, CancellationToken, Task> verify, CancellationToken cancellationToken);

    /// <summary>Checks the downloaded package once more, for an update which waited before it is applied.</summary>
    /// <param name="verify">Checks a package file.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    /// <exception cref="LauncherPackageRejectedException">When the package fails a check.</exception>
    Task RecheckAsync(Func<string, CancellationToken, Task> verify, CancellationToken cancellationToken);

    /// <summary>Ends this process, replaces the launcher with the downloaded package and starts it again.</summary>
    /// <param name="restartArguments">The command line of the new process.</param>
    void ApplyAndRestart(IReadOnlyList<string> restartArguments);
}
