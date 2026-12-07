// <copyright file="ManifestFetchFailure.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Sources;

/// <summary>Why one source did not provide a manifest.</summary>
public enum ManifestFetchFailure
{
    /// <summary>The source could not be reached.</summary>
    Network,

    /// <summary>The source answered with an error status.</summary>
    HttpStatus,

    /// <summary>The host is not allowed.</summary>
    HostNotAllowed,

    /// <summary>The document was rejected; see the inner exception.</summary>
    Rejected,
}
