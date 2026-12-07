// <copyright file="DiskSpaceProbe.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

/// <summary>Asks the drive of the installation.</summary>
internal sealed class DiskSpaceProbe : IDiskSpaceProbe
{
    /// <inheritdoc />
    public long GetAvailableBytes(string directory)
    {
        var root = Path.GetPathRoot(Path.GetFullPath(directory))!;

        // A network share has no drive information; a full one shows up as a failed write.
        return root.StartsWith(@"\\", StringComparison.Ordinal) ? long.MaxValue : new DriveInfo(root).AvailableFreeSpace;
    }
}
