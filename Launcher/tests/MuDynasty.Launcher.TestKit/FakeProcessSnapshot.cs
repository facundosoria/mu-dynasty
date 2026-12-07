// <copyright file="FakeProcessSnapshot.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

using MuDynasty.Launcher.Core.Integrity;

/// <summary>A list of processes which a test controls.</summary>
public sealed class FakeProcessSnapshot : IProcessSnapshotProvider
{
    /// <summary>Gets the processes of the next capture.</summary>
    public IList<RunningProcessInfo> Processes { get; } = [];

    /// <summary>Adds a process.</summary>
    /// <param name="imageName">The image name.</param>
    /// <param name="mainWindowTitle">The window title.</param>
    /// <returns>This snapshot.</returns>
    public FakeProcessSnapshot Add(string imageName, string? mainWindowTitle = null)
    {
        this.Processes.Add(new RunningProcessInfo(this.Processes.Count + 1, imageName, mainWindowTitle));
        return this;
    }

    /// <inheritdoc />
    public IReadOnlyList<RunningProcessInfo> Capture() => [.. this.Processes];
}
