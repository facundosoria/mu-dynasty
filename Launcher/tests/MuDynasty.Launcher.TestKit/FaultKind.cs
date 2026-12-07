// <copyright file="FaultKind.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

/// <summary>The kinds of <see cref="Fault"/>.</summary>
internal enum FaultKind
{
    /// <summary>See <see cref="Fault.CutAfter"/>.</summary>
    CutAfter,

    /// <summary>See <see cref="Fault.Status"/>.</summary>
    Status,

    /// <summary>See <see cref="Fault.IgnoreRange"/>.</summary>
    IgnoreRange,

    /// <summary>See <see cref="Fault.CorruptByte"/>.</summary>
    CorruptByte,

    /// <summary>See <see cref="Fault.Throttle"/>.</summary>
    Throttle,

    /// <summary>See <see cref="Fault.Delay"/>.</summary>
    Delay,

    /// <summary>See <see cref="Fault.Hang"/>.</summary>
    Hang,
}
