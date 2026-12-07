// <copyright file="ProductionKeys.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

/// <summary>The public root keys of the production launcher.</summary>
internal static class ProductionKeys
{
    // The base64 text of root-1.pub and root-2.pub (docs/puesta-en-marcha.md); packaging/Set-ProductionValues.ps1
    // fills them in. Only root keys belong here, never publishing or test keys, and never anything private.
    private const string Root1 = "__MU_SETUP_ROOT_1_PUB__"; // MU_SETUP: public key of root-1
    private const string Root2 = "__MU_SETUP_ROOT_2_PUB__"; // MU_SETUP: public key of root-2
    private const string PlaceholderStart = "__MU_SETUP_";

    /// <summary>
    /// Gets the offline root keys (root-1 and root-2). Empty while a placeholder is left: a Release launcher then
    /// refuses to start and Pack-Launcher.ps1 refuses to pack it.
    /// </summary>
    public static TrustedKey[] Roots { get; } = Compile(("root-1", Root1), ("root-2", Root2));

    private static TrustedKey[] Compile(params (string KeyId, string PublicKey)[] keys)
        => keys.Any(key => key.PublicKey.StartsWith(PlaceholderStart, StringComparison.Ordinal))
            ? []
            : [.. keys.Select(key => new TrustedKey(key.KeyId, Convert.FromBase64String(key.PublicKey)))];
}
