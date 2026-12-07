// <copyright file="ThrottledWriteStream.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

using System.IO;
using MuDynasty.Launcher.Core.Transfer;

/// <summary>
/// Writes into another stream at most a number of bytes, and no faster than the limit, if there is one. Whoever fills
/// it from a connection therefore reads no faster either. Disposing it leaves the other stream open.
/// </summary>
/// <param name="inner">Where the bytes go.</param>
/// <param name="limiter">The speed limit; <see langword="null"/> means none.</param>
/// <param name="maxBytes">The most bytes which are written; the write which would pass it throws
/// <see cref="LauncherPackageRejectedException"/> and writes nothing.</param>
/// <param name="downloadCancellation">Ends a wait for the limit, also when a write brings no token.</param>
internal sealed class ThrottledWriteStream(
    Stream inner, IBandwidthLimiter? limiter, long maxBytes, CancellationToken downloadCancellation) : Stream
{
    private long _written;

    /// <inheritdoc />
    public override bool CanRead => false;

    /// <inheritdoc />
    public override bool CanSeek => false;

    /// <inheritdoc />
    public override bool CanWrite => true;

    /// <inheritdoc />
    public override long Length => inner.Length;

    /// <inheritdoc />
    public override long Position
    {
        get => inner.Position;
        set => throw new NotSupportedException();
    }

    /// <inheritdoc />
    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        if (buffer.Length > maxBytes - this._written)
        {
            throw new LauncherPackageRejectedException($"The package is larger than {maxBytes} bytes.");
        }

        var token = cancellationToken.CanBeCanceled ? cancellationToken : downloadCancellation;
        if (limiter is not null)
        {
            await limiter.WaitAsync(buffer.Length, token).ConfigureAwait(false);
        }

        await inner.WriteAsync(buffer, token).ConfigureAwait(false);
        this._written += buffer.Length;
    }

    /// <inheritdoc />
    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        => this.WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    /// <inheritdoc />
    public override void Write(byte[] buffer, int offset, int count)
        => throw new NotSupportedException("A download is written asynchronously.");

    /// <inheritdoc />
    public override Task FlushAsync(CancellationToken cancellationToken) => inner.FlushAsync(cancellationToken);

    /// <inheritdoc />
    public override void Flush() => inner.Flush();

    /// <inheritdoc />
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc />
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc />
    public override void SetLength(long value) => throw new NotSupportedException();
}
