// <copyright file="IAuthenticodeVerifier.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

using Microsoft.Win32.SafeHandles;

/// <summary>Verifies the Authenticode signature of a file. Only used when publishers are pinned.</summary>
public interface IAuthenticodeVerifier
{
    /// <summary>Verifies an open file.</summary>
    /// <param name="file">The open handle of the file.</param>
    /// <param name="displayPath">The path, for Windows and the logs.</param>
    /// <param name="publishers">The accepted publishers.</param>
    /// <returns>The outcome.</returns>
    /// <remarks>
    /// WinVerifyTrust with WINTRUST_ACTION_GENERIC_VERIFY_V2, full chain, revocation check on the whole chain
    /// (cache allowed when offline), then the leaf subject CN and the issuing CA thumbprint must match a pinned
    /// publisher. Takes an open handle so the file cannot change between this check and the launch.
    /// </remarks>
    AuthenticodeResult Verify(SafeFileHandle file, string displayPath, IReadOnlyList<PinnedPublisher> publishers);
}
