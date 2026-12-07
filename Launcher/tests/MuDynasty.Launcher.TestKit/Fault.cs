// <copyright file="Fault.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

/// <summary>A misbehaviour of the <see cref="FakeCdnServer"/>.</summary>
public sealed record Fault
{
    private Fault(FaultKind kind)
    {
        this.Kind = kind;
    }

    /// <summary>Gets the kind.</summary>
    internal FaultKind Kind { get; }

    /// <summary>Gets the byte count, offset or speed of the fault.</summary>
    internal long Amount { get; private init; }

    /// <summary>Gets the status code.</summary>
    internal int Code { get; private init; }

    /// <summary>Gets how many requests the status applies to.</summary>
    internal int Times { get; private init; }

    /// <summary>Gets the delay.</summary>
    internal TimeSpan Duration { get; private init; }

    /// <summary>Closes the connection after some bytes of the body, although the full length was announced.</summary>
    /// <param name="bytes">The bytes which are still sent.</param>
    /// <returns>The fault.</returns>
    public static Fault CutAfter(long bytes) => new(FaultKind.CutAfter) { Amount = bytes };

    /// <summary>Answers with a status and no content.</summary>
    /// <param name="code">The status code, e.g. 500, 503, 404 or 416.</param>
    /// <param name="times">How many requests get it before the server behaves again.</param>
    /// <returns>The fault.</returns>
    public static Fault Status(int code, int times = 1) => new(FaultKind.Status) { Code = code, Times = times };

    /// <summary>Answers 200 with the complete body, whatever range was asked.</summary>
    /// <returns>The fault.</returns>
    public static Fault IgnoreRange() => new(FaultKind.IgnoreRange);

    /// <summary>Serves one changed byte.</summary>
    /// <param name="offset">The position inside the resource, not inside a range.</param>
    /// <returns>The fault.</returns>
    public static Fault CorruptByte(long offset) => new(FaultKind.CorruptByte) { Amount = offset };

    /// <summary>Sends the body slowly.</summary>
    /// <param name="bytesPerSecond">The speed.</param>
    /// <returns>The fault.</returns>
    public static Fault Throttle(int bytesPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytesPerSecond);
        return new(FaultKind.Throttle) { Amount = bytesPerSecond };
    }

    /// <summary>Waits before answering.</summary>
    /// <param name="delay">The delay.</param>
    /// <returns>The fault.</returns>
    public static Fault Delay(TimeSpan delay) => new(FaultKind.Delay) { Duration = delay };

    /// <summary>Never answers, until the client gives up or the server is disposed.</summary>
    /// <returns>The fault.</returns>
    public static Fault Hang() => new(FaultKind.Hang);
}
