// <copyright file="KeyIdFormat.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

using System.Text.RegularExpressions;

/// <summary>The form of a key id.</summary>
internal static partial class KeyIdFormat
{
    /// <summary>Checks a key id: 2 to 32 lowercase letters, digits and hyphens, not starting with a hyphen.</summary>
    /// <param name="keyId">The key id.</param>
    /// <returns><see langword="true"/> if it is valid.</returns>
    public static bool IsValid(string keyId) => Pattern().IsMatch(keyId);

    [GeneratedRegex(@"^[a-z0-9][a-z0-9-]{1,31}\z")]
    private static partial Regex Pattern();
}
