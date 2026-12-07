// <copyright file="EnvelopeError.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

/// <summary>Why an envelope could not be parsed.</summary>
internal enum EnvelopeError
{
    /// <summary>The envelope was parsed.</summary>
    None,

    /// <summary>The envelope is not well formed.</summary>
    Malformed,

    /// <summary>The format is unknown.</summary>
    UnsupportedFormat,
}
