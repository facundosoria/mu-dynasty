// <copyright file="InsufficientDiskSpaceException.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

/// <summary>The drive does not have enough free space for an update.</summary>
public sealed class InsufficientDiskSpaceException : IOException
{
    /// <summary>Initializes a new instance of the <see cref="InsufficientDiskSpaceException"/> class.</summary>
    /// <param name="requiredBytes">The needed bytes.</param>
    /// <param name="availableBytes">The free bytes.</param>
    public InsufficientDiskSpaceException(long requiredBytes, long availableBytes)
        : base($"The update needs {requiredBytes} bytes, but only {availableBytes} are free.")
    {
        this.RequiredBytes = requiredBytes;
        this.AvailableBytes = availableBytes;
    }

    /// <summary>Gets the needed bytes.</summary>
    public long RequiredBytes { get; }

    /// <summary>Gets the free bytes.</summary>
    public long AvailableBytes { get; }
}
