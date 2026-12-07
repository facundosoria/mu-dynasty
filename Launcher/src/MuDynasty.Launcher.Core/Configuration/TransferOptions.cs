// <copyright file="TransferOptions.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Configuration;

/// <summary>How files are downloaded.</summary>
/// <param name="Parallelism">How many downloads run at once.</param>
/// <param name="MaxBytesPerSecond">The bandwidth limit; <see langword="null"/> means no limit.</param>
/// <param name="AttemptsPerMirror">
/// The failed attempts in a row before the next mirror. The default waits between them add up to 8 to 16 seconds,
/// so that a short loss of the network does not end the download.
/// </param>
/// <param name="RequestTimeout">The time per read without progress; the default value means 30 seconds.</param>
public sealed record TransferOptions(
    int Parallelism = 8,
    long? MaxBytesPerSecond = null,
    int AttemptsPerMirror = 7,
    TimeSpan RequestTimeout = default)
{
    private static readonly TimeSpan DefaultRequestTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Gets the time per read without progress; 30 seconds unless set.</summary>
    public TimeSpan RequestTimeout { get; init; } = RequestTimeout == default ? DefaultRequestTimeout : RequestTimeout;
}
