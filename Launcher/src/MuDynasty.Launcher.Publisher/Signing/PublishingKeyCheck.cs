// <copyright file="PublishingKeyCheck.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Signing;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;

/// <summary>Refuses to sign a manifest with keys which launchers would not accept.</summary>
internal static class PublishingKeyCheck
{
    /// <summary>How long before an expiration the publisher warns.</summary>
    public static readonly TimeSpan ExpirationWarning = TimeSpan.FromDays(30);

    /// <summary>Checks both signers against the published keys document.</summary>
    /// <param name="keys">The published keys document.</param>
    /// <param name="channelKey">The key of the channel.</param>
    /// <param name="executablesKey">The key of the executables.</param>
    /// <param name="channel">The channel of the manifest.</param>
    /// <param name="hasLauncherBlock">Whether the manifest names a launcher release.</param>
    /// <param name="now">The current time.</param>
    /// <returns>Warnings about documents which expire soon.</returns>
    public static IReadOnlyList<string> Check(
        KeysDocument keys,
        SigningKey channelKey,
        SigningKey executablesKey,
        ManifestChannel channel,
        bool hasLauncherBlock,
        DateTimeOffset now)
    {
        var warnings = new List<string>();
        var executableRoles = KeyRoles.Executables | (hasLauncherBlock ? KeyRoles.Launcher : KeyRoles.None);
        var first = Find(keys, channelKey, channel, now, warnings);
        var second = Find(keys, executablesKey, channel, now, warnings);
        Require(first, KeyRoles.Client);
        Require(second, KeyRoles.Executables);

        var granted = first.Roles | second.Roles;
        var missing = (KeyRoles.Client | KeyRoles.Integrity | executableRoles) & ~granted;
        if (missing != KeyRoles.None)
        {
            throw PublisherException.Signature($"The two keys do not grant the roles the manifest needs: {missing}.");
        }

        if (keys.ExpiresAt - now < ExpirationWarning)
        {
            warnings.Add($"The keys document expires on {keys.ExpiresAt:yyyy-MM-dd}. Sign a new one with a root key.");
        }

        return warnings;
    }

    private static void Require(PublishingKey key, KeyRoles role)
    {
        if (!key.Roles.HasFlag(role))
        {
            throw PublisherException.Signature($"The key '{key.KeyId}' does not have the role {role}.");
        }
    }

    private static PublishingKey Find(
        KeysDocument keys,
        SigningKey signer,
        ManifestChannel channel,
        DateTimeOffset now,
        List<string> warnings)
    {
        if (keys.Revoked.Contains(signer.KeyId))
        {
            throw PublisherException.Signature($"The key '{signer.KeyId}' is revoked.");
        }

        var key = keys.Keys.FirstOrDefault(candidate => candidate.KeyId == signer.KeyId)
            ?? throw PublisherException.Signature($"The key '{signer.KeyId}' is not in the published keys document.");
        if (!key.PublicKey.Span.SequenceEqual(signer.PublicKey.Span))
        {
            throw PublisherException.Signature($"The key file of '{signer.KeyId}' does not match the published public key.");
        }

        if (key.NotAfter <= now)
        {
            throw PublisherException.Signature($"The key '{signer.KeyId}' expired on {key.NotAfter:yyyy-MM-dd}.");
        }

        if (!key.Channels.Contains(channel))
        {
            throw PublisherException.Signature($"The key '{signer.KeyId}' may not sign the {Channels.Name(channel)} channel.");
        }

        if (key.NotAfter - now < ExpirationWarning)
        {
            warnings.Add($"The key '{signer.KeyId}' expires on {key.NotAfter:yyyy-MM-dd}.");
        }

        return key;
    }
}
