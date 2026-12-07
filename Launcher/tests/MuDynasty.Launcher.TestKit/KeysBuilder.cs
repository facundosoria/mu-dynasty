// <copyright file="KeysBuilder.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.TestKit;

using System.Text.Json.Nodes;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Security;

/// <summary>Builds keys documents. A new builder describes a valid document with the test publishing keys.</summary>
public sealed class KeysBuilder
{
    /// <summary>The version of a new builder.</summary>
    public const long DefaultVersion = 5;

    /// <summary>The minimum stable manifest sequence of a new builder.</summary>
    public const long DefaultStableMinimumSequence = 5;

    private static readonly string[] Both = ["stable", "test"];
    private static readonly string[] Stable = ["stable"];
    private static readonly string[] ClientRoles = ["client", "integrity"];

    private readonly List<Action<JsonObject>> _mutations = [];
    private readonly List<JsonObject> _keys = [];

    /// <summary>Initializes a new instance of the <see cref="KeysBuilder"/> class.</summary>
    public KeysBuilder()
    {
        var notAfter = new DateTimeOffset(2027, 6, 1, 0, 0, 0, TimeSpan.Zero);
        this.AddKey(TestKeys.PubStable, Stable, ClientRoles, notAfter)
            .AddKey(TestKeys.PubStableNext, Stable, ClientRoles, notAfter)
            .AddKey(TestKeys.PubTest, ["test"], ClientRoles, notAfter)
            .AddKey(TestKeys.PubExpired, Stable, ClientRoles, new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero))
            .AddKey(TestKeys.PubNoRole, Stable, ["executables"], notAfter)
            .AddKey(TestKeys.Exec, Both, ["executables", "launcher"], notAfter);
    }

    /// <summary>Gets or sets the document version.</summary>
    public long Version { get; set; } = DefaultVersion;

    /// <summary>Gets or sets the publication time.</summary>
    public DateTimeOffset PublishedAt { get; set; } = TestClock.Now.AddDays(-1);

    /// <summary>Gets or sets the expiration time.</summary>
    public DateTimeOffset ExpiresAt { get; set; } = TestClock.Now.AddDays(365);

    /// <summary>Gets the ids of the revoked keys.</summary>
    public IList<string> Revoked { get; } = [TestKeys.PubRevoked.KeyId];

    /// <summary>Gets the minimum manifest sequence per channel name.</summary>
    public IDictionary<string, long> MinimumManifestSequence { get; } =
        new Dictionary<string, long>(StringComparer.Ordinal) { ["stable"] = DefaultStableMinimumSequence, ["test"] = 1 };

    /// <summary>Adds a publishing key.</summary>
    /// <param name="key">The key.</param>
    /// <param name="channels">The channel names.</param>
    /// <param name="roles">The role names.</param>
    /// <param name="notAfter">The end of its validity.</param>
    /// <returns>This builder.</returns>
    public KeysBuilder AddKey(TestKey key, IEnumerable<string> channels, IEnumerable<string> roles, DateTimeOffset notAfter)
    {
        ArgumentNullException.ThrowIfNull(key);
        this._keys.Add(new JsonObject
        {
            ["keyId"] = key.KeyId,
            ["publicKey"] = Convert.ToBase64String(key.PublicKey.Span),
            ["channels"] = new JsonArray([.. channels.Select(channel => (JsonNode)channel)]),
            ["roles"] = new JsonArray([.. roles.Select(role => (JsonNode)role)]),
            ["notAfter"] = TestClock.Format(notAfter),
        });
        return this;
    }

    /// <summary>Removes every publishing key.</summary>
    /// <returns>This builder.</returns>
    public KeysBuilder ClearKeys()
    {
        this._keys.Clear();
        return this;
    }

    /// <summary>Changes the document after it is generated, to break any field.</summary>
    /// <param name="mutation">The change.</param>
    /// <returns>This builder.</returns>
    public KeysBuilder Mutate(Action<JsonObject> mutation)
    {
        this._mutations.Add(mutation);
        return this;
    }

    /// <summary>Builds the document.</summary>
    /// <returns>The JSON object.</returns>
    public JsonObject BuildDocument()
    {
        var minimum = new JsonObject();
        foreach (var (channel, sequence) in this.MinimumManifestSequence)
        {
            minimum[channel] = sequence;
        }

        var document = new JsonObject
        {
            ["schema"] = 1,
            ["product"] = "mu-dynasty-client",
            ["version"] = this.Version,
            ["publishedAt"] = TestClock.Format(this.PublishedAt),
            ["expiresAt"] = TestClock.Format(this.ExpiresAt),
            ["keys"] = new JsonArray([.. this._keys.Select(key => key.DeepClone())]),
            ["revoked"] = new JsonArray([.. this.Revoked.Select(id => (JsonNode)id)]),
            ["minimumManifestSequence"] = minimum,
        };
        this._mutations.ForEach(mutation => mutation(document));
        return document;
    }

    /// <summary>Builds the payload bytes.</summary>
    /// <returns>UTF-8 JSON.</returns>
    public byte[] BuildPayload() => TestJson.Serialize(this.BuildDocument(), "\n");

    /// <summary>Builds a signed envelope.</summary>
    /// <param name="signers">The signing keys; <see cref="TestKeys.Root1"/> if none are given.</param>
    /// <returns>The envelope.</returns>
    public byte[] BuildEnvelope(params TestKey[] signers)
    {
        ArgumentNullException.ThrowIfNull(signers);
        return TestSigner.CreateEnvelope(this.BuildPayload(), TestSigningDomain.Keys, signers.Length > 0 ? signers : [TestKeys.Root1]);
    }

    /// <summary>Builds the envelope and reads it with the real reader and the test roots.</summary>
    /// <returns>The verified keys, as of <see cref="TestClock.Now"/>.</returns>
    public VerifiedKeys BuildVerified()
        => KeysReaderFactory.Create(TestKeys.RootRing, new LauncherLimits())
            .Read(this.BuildEnvelope(), new KeysReadOptions(0, TestClock.Now, TestClock.Tolerance));
}
