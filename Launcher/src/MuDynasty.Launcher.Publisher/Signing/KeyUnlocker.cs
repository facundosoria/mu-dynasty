// <copyright file="KeyUnlocker.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Signing;

/// <summary>Unlocks key files with a password which is typed on the console.</summary>
internal static class KeyUnlocker
{
    /// <summary>Asks for the password of a key and unlocks it.</summary>
    /// <param name="environment">The environment.</param>
    /// <param name="path">The key file.</param>
    /// <param name="keyId">The id of the key.</param>
    /// <returns>The key.</returns>
    public static SigningKey Unlock(PublisherEnvironment environment, string path, string keyId)
    {
        var password = environment.Console.ReadSecret($"Password of the key '{keyId}'");
        try
        {
            return PrivateKeyFile.Load(environment.Resolve(path), keyId, password);
        }
        finally
        {
            Array.Clear(password);
        }
    }
}
