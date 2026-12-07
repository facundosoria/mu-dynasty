// <copyright file="TrustedKeyRing.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Security;

/// <summary>The root keys which the launcher trusts. Publishing keys come from a signed keys document.</summary>
public sealed class TrustedKeyRing
{
    private const int PublicKeyLength = 32;

    private readonly Dictionary<string, TrustedKey> _keys = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="TrustedKeyRing"/> class.</summary>
    /// <param name="keys">The keys.</param>
    /// <exception cref="ArgumentNullException">When the list or one of its keys is null.</exception>
    /// <exception cref="ArgumentException">When a key id is badly formed or appears twice, or a key does not have 32 bytes.</exception>
    public TrustedKeyRing(IEnumerable<TrustedKey> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        foreach (var key in keys)
        {
            ArgumentNullException.ThrowIfNull(key, nameof(keys));
            if (key.KeyId is null || !KeyIdFormat.IsValid(key.KeyId))
            {
                throw new ArgumentException($"The key id '{key.KeyId}' is badly formed.", nameof(keys));
            }

            if (key.PublicKey.Length != PublicKeyLength)
            {
                throw new ArgumentException($"The public key of '{key.KeyId}' does not have {PublicKeyLength} bytes.", nameof(keys));
            }

            // Copied, so that the caller cannot change a trusted key afterwards.
            if (!this._keys.TryAdd(key.KeyId, key with { PublicKey = key.PublicKey.ToArray() }))
            {
                throw new ArgumentException($"The key id '{key.KeyId}' appears twice.", nameof(keys));
            }
        }
    }

    /// <summary>Gets the root keys compiled into this launcher. Empty until the production keys exist (L-Fase 0).</summary>
    public static TrustedKeyRing Production { get; } = new(ProductionKeys.Roots);

    /// <summary>Gets the keys.</summary>
    public IReadOnlyCollection<TrustedKey> Keys => this._keys.Values;

    /// <summary>Looks up a key by its id.</summary>
    /// <param name="keyId">The key id.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> if the key is part of the ring.</returns>
    public bool TryGet(string keyId, out TrustedKey key) => this._keys.TryGetValue(keyId, out key!);
}
