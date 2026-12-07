// <copyright file="VerifiedGameLauncher.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Launch;

using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.Storage;

/// <summary>Starts the game only from executables which match the manifest.</summary>
/// <remarks>
/// Every executable of the manifest is opened so that nobody else can write, rename or delete it, and verified
/// through that very handle. The handles stay open until the game shows its main window or
/// <see cref="HoldLimit"/> passed, because the game loads its libraries a moment after its start. With the
/// handles open and right before the start, the game folder is inspected once more for extra files which block.
/// </remarks>
internal sealed partial class VerifiedGameLauncher : IGameLauncher
{
    /// <summary>The prefix of the variables of the client, which the game never inherits.</summary>
    public const string ClientVariablePrefix = "MU_";

    private static readonly TimeSpan DefaultHoldLimit = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(100);

    private readonly IFileHasher _hasher;
    private readonly IAuthenticodeVerifier _authenticode;
    private readonly LauncherCoreOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<VerifiedGameLauncher> _logger;
    private readonly IExtraFileInspector _extraFiles;

    /// <summary>Initializes a new instance of the <see cref="VerifiedGameLauncher"/> class.</summary>
    /// <param name="hasher">The hasher.</param>
    /// <param name="authenticode">The verifier of code signatures.</param>
    /// <param name="options">The options.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="extraFiles">Finds extra files; the one of the launcher if not given.</param>
    public VerifiedGameLauncher(
        IFileHasher hasher,
        IAuthenticodeVerifier authenticode,
        LauncherCoreOptions options,
        TimeProvider timeProvider,
        ILogger<VerifiedGameLauncher> logger,
        IExtraFileInspector? extraFiles = null)
    {
        this._extraFiles = extraFiles ?? new ExtraFileInspector();
        this._hasher = hasher;
        this._authenticode = authenticode;
        this._options = options;
        this._timeProvider = timeProvider;
        this._logger = logger;
    }

    /// <summary>Gets the longest time for which the executables stay locked after the start.</summary>
    internal TimeSpan HoldLimit { get; init; } = DefaultHoldLimit;

    /// <summary>Gets the test whether the started game shows its main window.</summary>
    internal Func<Process, bool> HasMainWindow { get; init; } = process => process.MainWindowHandle != 0;

    /// <inheritdoc />
    public async ValueTask<GameSession> LaunchAsync(VerifiedManifest manifest, InstallLayout layout, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(layout);
        var entry = manifest.Manifest.Client.Entry;
        var executables = manifest.Manifest.Files.Where(file => file.Kind == FileKind.Executable).ToList();
        if (executables.All(file => file.Path != entry))
        {
            throw new ExecutableMismatchException(entry);
        }

        var locks = new List<FileStream>(executables.Count);
        try
        {
            foreach (var file in executables)
            {
                locks.Add(await this.OpenVerifiedAsync(file, layout, cancellationToken).ConfigureAwait(false));
            }

            // The caller inspected the folder before it repaired and configured the game, which takes long enough
            // to plant a library. Looking again right before the start leaves only an instant for that.
            await this.RefuseBlockingFilesAsync(manifest, layout, cancellationToken).ConfigureAwait(false);

            cancellationToken.ThrowIfCancellationRequested();
            var process = Start(entry.ToFullPath(layout.GameDirectory), layout.GameDirectory);
            var startedAt = this._timeProvider.GetUtcNow();
            var id = process.Id;
            var exited = this.ObserveAsync(process, [.. locks]);
            locks.Clear();
            this.LogStarted(id, executables.Count);
            return new GameSession(id, exited, startedAt);
        }
        finally
        {
            locks.ForEach(stream => stream.Dispose());
        }
    }

    private static Process Start(string path, string workingDirectory)
    {
        var start = new ProcessStartInfo(path)
        {
            UseShellExecute = false,
            WorkingDirectory = workingDirectory,
        };
        foreach (var name in start.Environment.Keys
            .Where(name => name.StartsWith(ClientVariablePrefix, StringComparison.OrdinalIgnoreCase))
            .ToList())
        {
            start.Environment.Remove(name);
        }

        return Process.Start(start) ?? throw new Win32Exception("Windows did not start the game.");
    }

    private async Task RefuseBlockingFilesAsync(VerifiedManifest manifest, InstallLayout layout, CancellationToken cancellationToken)
    {
        var findings = await this._extraFiles.InspectAsync(layout, manifest, cancellationToken).ConfigureAwait(false);
        if (findings.Any(finding => finding.Action == ExtraFileAction.Block))
        {
            this.LogBlocked();
            throw new ExtraFilesBlockedException(findings);
        }
    }

    private async Task<FileStream> OpenVerifiedAsync(ManifestFile file, InstallLayout layout, CancellationToken cancellationToken)
    {
        var path = SafePath.Ensure(layout.Root, file.Path.ToFullPath(layout.GameDirectory));
        FileStream? stream = null;
        try
        {
            try
            {
                // Not FileOptions.Asynchronous: through such a handle WinVerifyTrust finds every signature invalid.
                stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 0, FileOptions.SequentialScan);
            }
            catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
            {
                throw new ExecutableMismatchException(file.Path);
            }

            if (await this._hasher.HashStreamAsync(stream, cancellationToken).ConfigureAwait(false) != file.Sha256)
            {
                this.LogWrongContent(file.Path.Value);
                throw new ExecutableMismatchException(file.Path);
            }

            // Without a pinned publisher the two signatures of the manifest are what vouches for the file.
            if (this._options.PinnedPublishers.Count > 0)
            {
                var result = this._authenticode.Verify(stream.SafeFileHandle, path, this._options.PinnedPublishers);
                if (result != AuthenticodeResult.Valid)
                {
                    this.LogWrongSignature(file.Path.Value, result);
                    throw new ExecutableMismatchException(file.Path);
                }
            }

            var verified = stream;
            stream = null;
            return verified;
        }
        finally
        {
            if (stream is not null)
            {
                await stream.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    // Owns the process and the locked files: releases the files, then reports how the game ended.
    private async Task<int> ObserveAsync(Process process, FileStream[] locks)
    {
        using (process)
        {
            try
            {
                var started = this._timeProvider.GetTimestamp();
                while (this._timeProvider.GetElapsedTime(started) < this.HoldLimit && !this.IsUp(process))
                {
                    await Task.Delay(PollInterval, this._timeProvider).ConfigureAwait(false);
                }
            }
            finally
            {
                foreach (var stream in locks)
                {
                    await stream.DisposeAsync().ConfigureAwait(false);
                }
            }

            await process.WaitForExitAsync().ConfigureAwait(false);
            return process.ExitCode;
        }
    }

    // Whether there is nothing left to protect: the window is up, or the game already ended.
    private bool IsUp(Process process)
    {
        try
        {
            process.Refresh();
            return process.HasExited || this.HasMainWindow(process);
        }
        catch (InvalidOperationException)
        {
            // It ended between the two questions.
            return true;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "An extra file appeared before the start; the game is not started.")]
    private partial void LogBlocked();

    [LoggerMessage(Level = LogLevel.Information, Message = "The game started as process {ProcessId}; {Count} executables verified.")]
    private partial void LogStarted(int processId, int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The executable {Path} does not match the manifest.")]
    private partial void LogWrongContent(string path);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The code signature of {Path} is not accepted ({Result}).")]
    private partial void LogWrongSignature(string path, AuthenticodeResult result);
}
