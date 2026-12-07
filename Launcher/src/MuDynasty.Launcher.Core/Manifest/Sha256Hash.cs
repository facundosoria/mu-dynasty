// <copyright file="Sha256Hash.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

using System.Buffers;
using System.Diagnostics.CodeAnalysis;

/// <summary>A SHA-256 hash. Text form: 64 lowercase hex characters.</summary>
/// <remarks>
/// The default value is the hash with 32 zero bytes: <c>default(Sha256Hash)</c> equals that hash and cannot be told
/// apart from it. Use <c>Sha256Hash?</c> where a hash may be missing.
/// </remarks>
[SuppressMessage("Design", "CA1036:Override methods on comparable types", Justification = "The contract only offers ordering through CompareTo.")]
public readonly record struct Sha256Hash : IComparable<Sha256Hash>
{
    /// <summary>The length of a hash in bytes.</summary>
    public const int Length = 32;

    private static readonly SearchValues<char> HexCharacters = SearchValues.Create("0123456789abcdef");

    private static readonly byte[] Zero = new byte[Length];

    private readonly byte[]? _bytes;

    private Sha256Hash(byte[] bytes)
    {
        this._bytes = bytes;
    }

    /// <summary>Creates a hash from its bytes.</summary>
    /// <param name="bytes">Exactly 32 bytes.</param>
    /// <returns>The hash.</returns>
    /// <exception cref="ArgumentException">When the length is not 32.</exception>
    public static Sha256Hash FromBytes(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length != Length)
        {
            throw new ArgumentException($"A SHA-256 hash has {Length} bytes.", nameof(bytes));
        }

        return new Sha256Hash(bytes.ToArray());
    }

    /// <summary>Parses the lowercase hex form of a hash.</summary>
    /// <param name="hex">64 lowercase hex characters.</param>
    /// <returns>The hash.</returns>
    /// <exception cref="FormatException">When the text is not 64 lowercase hex characters.</exception>
    public static Sha256Hash Parse(string hex)
    {
        ArgumentNullException.ThrowIfNull(hex);
        return TryParse(hex, out var hash)
            ? hash
            : throw new FormatException("A SHA-256 hash is written as 64 lowercase hex characters.");
    }

    /// <summary>Tries to parse the lowercase hex form of a hash.</summary>
    /// <param name="hex">The text.</param>
    /// <param name="hash">The hash, if the text is valid.</param>
    /// <returns><see langword="true"/> if the text is 64 lowercase hex characters.</returns>
    public static bool TryParse(string? hex, out Sha256Hash hash)
    {
        hash = default;
        if (hex is null || hex.Length != Length * 2 || hex.AsSpan().ContainsAnyExcept(HexCharacters))
        {
            return false;
        }

        hash = new Sha256Hash(Convert.FromHexString(hex));
        return true;
    }

    /// <summary>Gets the bytes of the hash.</summary>
    /// <returns>The 32 bytes.</returns>
    public ReadOnlySpan<byte> AsSpan() => this._bytes ?? Zero;

    /// <summary>Gets the lowercase hex form.</summary>
    /// <returns>64 lowercase hex characters.</returns>
    public override string ToString() => Convert.ToHexStringLower(this.AsSpan());

    /// <inheritdoc />
    public int CompareTo(Sha256Hash other) => this.AsSpan().SequenceCompareTo(other.AsSpan());

    /// <summary>Compares the bytes of two hashes.</summary>
    /// <param name="other">The other hash.</param>
    /// <returns><see langword="true"/> if the bytes are equal.</returns>
    public bool Equals(Sha256Hash other) => this.AsSpan().SequenceEqual(other.AsSpan());

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hashCode = default(HashCode);
        hashCode.AddBytes(this.AsSpan());
        return hashCode.ToHashCode();
    }
}
