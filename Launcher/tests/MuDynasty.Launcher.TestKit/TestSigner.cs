// <copyright file="TestSigner.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

using System.Text.Json;
using System.Text.Json.Nodes;
using MuDynasty.Launcher.Core.Security;

/// <summary>Signs payloads into envelopes.</summary>
public static class TestSigner
{
    /// <summary>Signs a payload.</summary>
    /// <param name="key">The key.</param>
    /// <param name="payload">The payload.</param>
    /// <param name="domain">The domain prefix.</param>
    /// <returns>The signature.</returns>
    public static byte[] Sign(TestKey key, byte[] payload, TestSigningDomain domain)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(payload);
        var message = domain switch
        {
            TestSigningDomain.Manifest => SignatureDomain.BuildManifestMessage(payload),
            TestSigningDomain.Keys => SignatureDomain.BuildKeysMessage(payload),
            _ => payload,
        };
        return key.SignRaw(message);
    }

    /// <summary>Creates an envelope with one signature per key.</summary>
    /// <param name="payload">The payload.</param>
    /// <param name="domain">The domain prefix.</param>
    /// <param name="signers">The keys.</param>
    /// <returns>The envelope as UTF-8 JSON with CRLF line ends.</returns>
    public static byte[] CreateEnvelope(byte[] payload, TestSigningDomain domain, params TestKey[] signers)
    {
        ArgumentNullException.ThrowIfNull(signers);
        var signatures = new JsonArray();
        foreach (var signer in signers)
        {
            signatures.Add((JsonNode)new JsonObject
            {
                ["keyId"] = signer.KeyId,
                ["alg"] = "ed25519",
                ["sig"] = Convert.ToBase64String(Sign(signer, payload, domain)),
            });
        }

        var envelope = new JsonObject
        {
            ["format"] = "mu-dynasty-envelope/1",
            ["payload"] = Convert.ToBase64String(payload),
            ["signatures"] = signatures,
        };
        return TestJson.Serialize(envelope, "\r\n");
    }
}
