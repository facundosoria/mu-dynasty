// <copyright file="UnavailableLauncherWorkflow.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.DesignTime;

using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>Stands in outside of the demo mode until the engine is connected; it can do nothing.</summary>
public sealed class UnavailableLauncherWorkflow : ILauncherWorkflow
{
    /// <inheritdoc />
    public event EventHandler<LauncherSnapshot>? SnapshotChanged
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public LauncherSnapshot Current { get; } = new(
        LauncherPhase.Error,
        PrimaryAction.None,
        false,
        null,
        null,
        new ServerStatus(ServerAvailability.Unknown, null),
        null,
        typeof(UnavailableLauncherWorkflow).Assembly.GetName().Version?.ToString(3) ?? string.Empty,
        null,
        0,
        [],
        [],
        new LauncherMessage(LauncherErrorCode.Unexpected, null, "The engine is not connected yet. Start with --demo."));

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public Task ExecutePrimaryActionAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public Task RepairAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public Task IsolateExtraFilesAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public Task DeleteExtraFilesAsync(IReadOnlyList<ExtraFileFinding> findings, CancellationToken cancellationToken) =>
        Task.CompletedTask;

    /// <inheritdoc />
    public void SetBandwidthLimit(long? bytesPerSecond)
    {
    }
}
