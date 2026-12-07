// <copyright file="KeysRejectedException.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

/// <summary>A keys document was rejected.</summary>
public sealed class KeysRejectedException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="KeysRejectedException"/> class.</summary>
    /// <param name="reason">The reason.</param>
    /// <param name="detail">A detail in English, for the logs.</param>
    public KeysRejectedException(KeysRejectionReason reason, string detail)
        : base($"Keys document rejected ({reason}): {detail}")
    {
        this.Reason = reason;
        this.Detail = detail;
    }

    /// <summary>Gets the reason.</summary>
    public KeysRejectionReason Reason { get; }

    /// <summary>Gets the detail in English, for logs; never shown raw to the player.</summary>
    public string Detail { get; }
}
