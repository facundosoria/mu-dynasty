// <copyright file="TestSigningDomain.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

/// <summary>Which domain prefix a test signature uses.</summary>
public enum TestSigningDomain
{
    /// <summary>The manifest domain.</summary>
    Manifest,

    /// <summary>The keys domain.</summary>
    Keys,

    /// <summary>No prefix, which must never verify.</summary>
    None,
}
