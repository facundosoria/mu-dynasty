// <copyright file="VectorGenerator.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

using System.Text.Json.Nodes;
using MuDynasty.Launcher.Core.Manifest;

/// <summary>
/// Generates the signature vectors of contracts/vectors/ from the fixed keys and clock. Ed25519 is deterministic,
/// so the output never changes unless the contract does.
/// </summary>
public static class VectorGenerator
{
    /// <summary>The keys document which every manifest vector is read with.</summary>
    public const string KeysFile = "keys/keys-valid.json";

    /// <summary>The name of the index file.</summary>
    public const string IndexFile = "vectors.json";

    private const string Valid = "valid";
    private const long RollbackMinimumSequence = 10;

    /// <summary>Generates every file.</summary>
    /// <returns>The bytes by path relative to the vectors folder, with '/' separators.</returns>
    public static IReadOnlyDictionary<string, byte[]> Generate()
    {
        var files = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
        var vectors = new List<TestVector>();
        AddManifestVectors(Add);
        AddPackVectors(Add);
        AddKeyVectors(Add);
        AddManifestKeyVectors(Add);
        files.Add(IndexFile, BuildIndex(vectors));
        return files;

        void Add(TestVector vector, byte[] bytes)
        {
            files.Add(vector.File, bytes);
            vectors.Add(vector);
        }
    }

    /// <summary>Writes every file into a folder.</summary>
    /// <param name="directory">The vectors folder.</param>
    public static void Write(string directory)
    {
        foreach (var (name, bytes) in Generate())
        {
            var path = Path.Combine(directory, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, bytes);
        }
    }

    private static void AddManifestVectors(Action<TestVector, byte[]> add)
    {
        var stable = TestKeys.PubStable;
        var exec = TestKeys.Exec;

        void Accepted(string name, string keyId, byte[] bytes) => add(new TestVector(name, "manifest", Valid, keyId, 0), bytes);
        void Rejected(string name, ManifestRejectionReason reason, byte[] bytes, long minimum = 0)
            => add(new TestVector(name, "manifest", reason.ToString(), null, minimum), bytes);
        byte[] Broken(Action<JsonObject> mutation) => new ManifestBuilder().Mutate(mutation).BuildEnvelope();

        Accepted("valid-minimal.json", stable.KeyId, new ManifestBuilder().BuildEnvelope());
        Accepted("valid-two-signatures.json", stable.KeyId, new ManifestBuilder().BuildEnvelope(stable, exec, TestKeys.Unknown));
        Accepted("valid-rotated-key.json", TestKeys.PubStableNext.KeyId, new ManifestBuilder().BuildEnvelope(TestKeys.PubStableNext, exec));

        Rejected("single-signature-client-only.json", ManifestRejectionReason.KeyMissingRole, new ManifestBuilder().BuildEnvelope(stable));
        Rejected("single-signature-exec-only.json", ManifestRejectionReason.KeyMissingRole, new ManifestBuilder().BuildEnvelope(exec));
        Rejected("tampered-payload-byte.json", ManifestRejectionReason.NoTrustedSignature, TamperPayload(new ManifestBuilder().BuildEnvelope()));
        Rejected("tampered-signature-bit.json", ManifestRejectionReason.NoTrustedSignature, TamperSignatures(new ManifestBuilder().BuildEnvelope()));
        Rejected("unknown-key.json", ManifestRejectionReason.NoTrustedSignature, new ManifestBuilder().BuildEnvelope(TestKeys.Unknown));
        Rejected(
            "wrong-domain.json",
            ManifestRejectionReason.NoTrustedSignature,
            TestSigner.CreateEnvelope(new ManifestBuilder().BuildPayload(), TestSigningDomain.None, stable, exec));
        Rejected(
            "expired.json",
            ManifestRejectionReason.Expired,
            new ManifestBuilder { PublishedAt = TestClock.Now.AddDays(-100), ExpiresAt = TestClock.Now.AddDays(-2) }.BuildEnvelope());
        Rejected(
            "not-yet-valid.json",
            ManifestRejectionReason.NotYetValid,
            new ManifestBuilder { PublishedAt = TestClock.Now.AddDays(2) }.BuildEnvelope());
        Rejected(
            "sequence-rollback.json",
            ManifestRejectionReason.SequenceRollback,
            new ManifestBuilder { Sequence = RollbackMinimumSequence - 1 }.BuildEnvelope(),
            RollbackMinimumSequence);
        Rejected("wrong-channel.json", ManifestRejectionReason.WrongChannel, new ManifestBuilder { Channel = "test" }.BuildEnvelope());
        Rejected("wrong-product.json", ManifestRejectionReason.WrongProduct, Broken(m => m["product"] = "another-product"));
        Rejected("schema-2.json", ManifestRejectionReason.UnsupportedSchema, Broken(m => m["schema"] = 2));
        Rejected("duplicate-key-in-json.json", ManifestRejectionReason.MalformedPayload, DuplicateSequence());
        Rejected("path-dotdot.json", ManifestRejectionReason.InvalidPath, WithExtraFile("Data/../../evil.bmd"));
        Rejected("path-ads.json", ManifestRejectionReason.InvalidPath, WithExtraFile("Main.exe:evil"));
        Rejected("path-reserved.json", ManifestRejectionReason.InvalidPath, WithExtraFile("Data/con.txt"));
        Rejected("path-short-name.json", ManifestRejectionReason.InvalidPath, WithExtraFile("MAIN~1.EXE"));
        Rejected("path-format-character.json", ManifestRejectionReason.InvalidPath, WithExtraFile("Data/tile\u202Egnp.bmd"));
        Rejected("path-no-break-space.json", ManifestRejectionReason.InvalidPath, WithExtraFile("Data/tile\u00A0.bmd"));
        Rejected("path-typographic-space.json", ManifestRejectionReason.InvalidPath, WithExtraFile("Data/tile\u2003.bmd"));
        Rejected("path-line-separator.json", ManifestRejectionReason.InvalidPath, WithExtraFile("Data/tile\u2028.bmd"));
        Rejected("path-hangul-filler.json", ManifestRejectionReason.InvalidPath, WithExtraFile("Data/tile\u3164.bmd"));
        Rejected("path-case-duplicate.json", ManifestRejectionReason.DuplicatePath, WithExtraFile("data/local/ITEM.bmd"));
        Rejected("dll-as-data.json", ManifestRejectionReason.InconsistentFile, WithExtraFile("version.dll"));
        Rejected("script-as-data.json", ManifestRejectionReason.InconsistentFile, WithExtraFile("Data/UI/extra.js"));
        Accepted(
            "valid-script-as-critical.json",
            stable.KeyId,
            new ManifestBuilder().AddFile("Data/UI/extra.js", "extra file"u8.ToArray(), FileKind.Critical).BuildEnvelope());
        Rejected("entry-missing.json", ManifestRejectionReason.InvalidEntry, new ManifestBuilder().RemoveFile("Main.exe").BuildEnvelope());
        Rejected("envelope-garbage.json", ManifestRejectionReason.MalformedEnvelope, "this is not an envelope\r\n"u8.ToArray());
    }

    private static void AddPackVectors(Action<TestVector, byte[]> add)
    {
        void Rejected(string name, ManifestRejectionReason reason, Action<JsonObject> mutation)
            => add(new TestVector(name, "manifest", reason.ToString(), null, 0), new ManifestBuilder().Mutate(mutation).BuildEnvelope());

        Rejected("pack-missing.json", ManifestRejectionReason.InconsistentFile, m => StoredObject(m, 0)["pack"] = new string('0', 64));
        Rejected(
            "pack-range-out-of-bounds.json",
            ManifestRejectionReason.InconsistentFile,
            m => StoredObject(m, 2)["offset"] = StoredObject(m, 2)["offset"]!.GetValue<long>() + 1);
        Rejected("pack-overlap.json", ManifestRejectionReason.OverlappingPackRange, m => StoredObject(m, 1)["offset"] = StoredObject(m, 1)["offset"]!.GetValue<long>() - 1);
        Rejected(
            "pack-unused.json",
            ManifestRejectionReason.InconsistentFile,
            m => m["packs"]!.AsArray().Add((JsonNode)new JsonObject { ["sha256"] = new string('f', 64), ["size"] = 10 }));

        // Two files with identical contents share one range.
        var dedup = new ManifestBuilder()
            .AddFile("Data/World1/tile.ozj", "same bytes"u8.ToArray())
            .AddFile("Data/World2/tile.ozj", "same bytes"u8.ToArray());
        add(new TestVector("valid-dedup-shared-range.json", "manifest", Valid, TestKeys.PubStable.KeyId, 0), dedup.BuildEnvelope());

        // The same range described with different file data.
        var mismatch = new ManifestBuilder()
            .AddFile("Data/World1/tile.ozj", "same bytes"u8.ToArray(), encoding: ObjectEncoding.Zstd)
            .AddFile("Data/World2/tile.ozj", "same bytes"u8.ToArray(), encoding: ObjectEncoding.Zstd)
            .Mutate(m => m["files"]![4]!["sha256"] = new string('a', 64));
        add(
            new TestVector("pack-shared-range-mismatch.json", "manifest", nameof(ManifestRejectionReason.OverlappingPackRange), null, 0),
            mismatch.BuildEnvelope());
    }

    private static void AddKeyVectors(Action<TestVector, byte[]> add)
    {
        void Accepted(string name, string rootKeyId, byte[] bytes) => add(new TestVector("keys/" + name, "keys", Valid, rootKeyId, 0), bytes);
        void Rejected(string name, string reason, byte[] bytes, long minimum = 0)
            => add(new TestVector("keys/" + name, "keys", reason, null, minimum), bytes);

        Accepted("keys-valid.json", TestKeys.Root1.KeyId, new KeysBuilder().BuildEnvelope(TestKeys.Root1));
        Accepted("keys-second-root.json", TestKeys.Root2.KeyId, new KeysBuilder().BuildEnvelope(TestKeys.Root2));
        Rejected("keys-signed-by-publishing-key.json", "NoTrustedRootSignature", new KeysBuilder().BuildEnvelope(TestKeys.PubStable));
        Rejected(
            "keys-manifest-domain.json",
            "NoTrustedRootSignature",
            TestSigner.CreateEnvelope(new KeysBuilder().BuildPayload(), TestSigningDomain.Manifest, TestKeys.Root1));
        Rejected(
            "keys-version-rollback.json",
            "VersionRollback",
            new KeysBuilder { Version = KeysBuilder.DefaultVersion - 1 }.BuildEnvelope(),
            KeysBuilder.DefaultVersion);
        Rejected(
            "keys-expired.json",
            "Expired",
            new KeysBuilder { PublishedAt = TestClock.Now.AddDays(-400), ExpiresAt = TestClock.Now.AddDays(-2) }.BuildEnvelope());
        Rejected(
            "keys-root-as-publishing.json",
            "InvalidKey",
            new KeysBuilder().AddKey(TestKeys.Root2, ["stable"], ["client"], TestClock.Now.AddDays(100)).BuildEnvelope());
        Rejected(
            "keys-key-with-client-and-exec.json",
            "InvalidKey",
            new KeysBuilder().AddKey(TestKeys.Unknown, ["stable"], ["client", "executables"], TestClock.Now.AddDays(100)).BuildEnvelope());
    }

    private static void AddManifestKeyVectors(Action<TestVector, byte[]> add)
    {
        var exec = TestKeys.Exec;
        void Rejected(string name, ManifestRejectionReason reason, byte[] bytes)
            => add(new TestVector("keys/" + name, "manifest", reason.ToString(), null, 0), bytes);

        Rejected(
            "manifest-keys-domain.json",
            ManifestRejectionReason.NoTrustedSignature,
            TestSigner.CreateEnvelope(new ManifestBuilder().BuildPayload(), TestSigningDomain.Keys, TestKeys.PubStable, exec));
        Rejected("manifest-revoked-key.json", ManifestRejectionReason.KeyRevoked, new ManifestBuilder().BuildEnvelope(TestKeys.PubRevoked, exec));
        Rejected("manifest-key-expired.json", ManifestRejectionReason.KeyExpired, new ManifestBuilder().BuildEnvelope(TestKeys.PubExpired, exec));
        Rejected(
            "manifest-test-key-on-stable.json",
            ManifestRejectionReason.KeyNotAllowedForChannel,
            new ManifestBuilder().BuildEnvelope(TestKeys.PubTest, exec));
        Rejected(
            "manifest-launcher-without-role.json",
            ManifestRejectionReason.KeyMissingRole,
            new ManifestBuilder().WithLauncher().BuildEnvelope(TestKeys.PubStable, TestKeys.PubNoRole));
        Rejected(
            "manifest-below-keys-minimum.json",
            ManifestRejectionReason.SequenceRollback,
            new ManifestBuilder { Sequence = KeysBuilder.DefaultStableMinimumSequence - 1 }.BuildEnvelope());
    }

    private static JsonNode StoredObject(JsonObject manifest, int file) => manifest["files"]![file]!["object"]!;

    private static byte[] WithExtraFile(string path)
        => new ManifestBuilder().AddFile(path, "extra file"u8.ToArray()).BuildEnvelope();

    private static byte[] DuplicateSequence()
    {
        var text = Encoding.UTF8.GetString(new ManifestBuilder().BuildPayload());
        var payload = Encoding.UTF8.GetBytes(text.Replace("\"sequence\": ", "\"sequence\": 21,\n  \"sequence\": ", StringComparison.Ordinal));
        return TestSigner.CreateEnvelope(payload, TestSigningDomain.Manifest, TestKeys.PubStable, TestKeys.Exec);
    }

    private static byte[] TamperPayload(byte[] envelope)
    {
        var document = JsonNode.Parse(envelope)!.AsObject();
        var payload = Convert.FromBase64String(document["payload"]!.GetValue<string>());

        // Changes the client version "1.0.0" without breaking the JSON.
        var version = payload.AsSpan().IndexOf("1.0.0"u8);
        payload[version] = (byte)'2';
        document["payload"] = Convert.ToBase64String(payload);
        return TestJson.Serialize(document, "\r\n");
    }

    private static byte[] TamperSignatures(byte[] envelope)
    {
        var document = JsonNode.Parse(envelope)!.AsObject();
        foreach (var signature in document["signatures"]!.AsArray())
        {
            var bytes = Convert.FromBase64String(signature!["sig"]!.GetValue<string>());
            bytes[0] ^= 1;
            signature["sig"] = Convert.ToBase64String(bytes);
        }

        return TestJson.Serialize(document, "\r\n");
    }

    private static byte[] BuildIndex(List<TestVector> vectors)
    {
        var entries = new JsonArray();
        foreach (var vector in vectors.OrderBy(vector => vector.File, StringComparer.Ordinal))
        {
            var entry = new JsonObject { ["file"] = vector.File, ["type"] = vector.Type, ["expected"] = vector.Expected };
            if (vector.KeyId is not null)
            {
                entry["keyId"] = vector.KeyId;
            }

            if (vector.Minimum > 0)
            {
                entry[vector.Type == "keys" ? "minimumVersion" : "minimumSequence"] = vector.Minimum;
            }

            entries.Add((JsonNode)entry);
        }

        var roots = new JsonArray();
        foreach (var root in new[] { TestKeys.Root1, TestKeys.Root2 })
        {
            var publicKey = Convert.ToBase64String(root.PublicKey.Span);
            roots.Add((JsonNode)new JsonObject { ["keyId"] = root.KeyId, ["publicKey"] = publicKey });
        }

        var index = new JsonObject
        {
            ["now"] = TestClock.Format(TestClock.Now),
            ["clockSkewHours"] = TestClock.Tolerance.TotalHours,
            ["channel"] = "stable",
            ["rootKeys"] = roots,
            ["keys"] = KeysFile,
            ["vectors"] = entries,
        };
        return TestJson.Serialize(index, "\r\n");
    }
}
