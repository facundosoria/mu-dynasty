// <copyright file="TransferContext.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

using Microsoft.Extensions.Logging;
using MuDynasty.Launcher.Core.Sources;

/// <summary>What the pack downloads of one update share.</summary>
/// <param name="Http">The guarded requests.</param>
/// <param name="Stager">The cache files.</param>
/// <param name="Tracker">The progress.</param>
/// <param name="Limiter">The speed limit.</param>
/// <param name="Mirrors">The base URLs, tried in order.</param>
/// <param name="AttemptsPerMirror">The failed attempts after which the next mirror is tried.</param>
/// <param name="RequestTimeout">The longest time without progress.</param>
/// <param name="DelayAsync">Waits between two attempts.</param>
/// <param name="Logger">The logger.</param>
internal sealed record TransferContext(
    GuardedHttp Http,
    ObjectStager Stager,
    TransferTracker Tracker,
    IBandwidthLimiter Limiter,
    IReadOnlyList<Uri> Mirrors,
    int AttemptsPerMirror,
    TimeSpan RequestTimeout,
    Func<TimeSpan, CancellationToken, Task> DelayAsync,
    ILogger Logger);
