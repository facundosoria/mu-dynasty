// <copyright file="ManifestRejectedException.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>A manifest was rejected.</summary>
public sealed class ManifestRejectedException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="ManifestRejectedException"/> class.</summary>
    /// <param name="reason">The reason.</param>
    /// <param name="detail">A detail in English, for the logs.</param>
    public ManifestRejectedException(ManifestRejectionReason reason, string detail)
        : base($"Manifest rejected ({reason}): {detail}")
    {
        this.Reason = reason;
        this.Detail = detail;
    }

    /// <summary>Gets the reason.</summary>
    public ManifestRejectionReason Reason { get; }

    /// <summary>Gets the detail in English, for logs; never shown raw to the player.</summary>
    public string Detail { get; }
}
