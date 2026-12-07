// <copyright file="IBandwidthLimiter.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

/// <summary>Limits the download speed.</summary>
public interface IBandwidthLimiter
{
    /// <summary>Gets or sets the limit, changeable while downloading (Settings).</summary>
    long? MaxBytesPerSecond { get; set; }

    /// <summary>Waits until the bytes may be received.</summary>
    /// <param name="bytes">The number of bytes.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    ValueTask WaitAsync(int bytes, CancellationToken cancellationToken);
}
