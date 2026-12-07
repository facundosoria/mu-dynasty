// <copyright file="Sha256HashTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Hashing;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>Checks the hash value.</summary>
[TestFixture]
public class Sha256HashTests
{
    private const string Hex = "000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f";

    /// <summary>The text form goes there and back.</summary>
    [Test]
    public void TextRoundTrip()
    {
        var hash = Sha256Hash.Parse(Hex);

        Assert.That(hash.ToString(), Is.EqualTo(Hex));
        Assert.That(Sha256Hash.FromBytes(hash.AsSpan()), Is.EqualTo(hash));
        Assert.That(Sha256Hash.FromBytes(hash.AsSpan()).GetHashCode(), Is.EqualTo(hash.GetHashCode()));
    }

    /// <summary>Only 64 lowercase hex characters are accepted.</summary>
    /// <param name="text">The text.</param>
    [TestCase("")]
    [TestCase("00")]
    [TestCase("000102030405060708090A0B0C0D0E0F101112131415161718191A1B1C1D1E1F")]
    [TestCase("g00102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f")]
    public void InvalidTextIsRefused(string text)
    {
        Assert.That(Sha256Hash.TryParse(text, out _), Is.False);
        Assert.That(() => Sha256Hash.Parse(text), Throws.TypeOf<FormatException>());
    }

    /// <summary>Only 32 bytes make a hash.</summary>
    [Test]
    public void WrongByteCountThrows() => Assert.That(() => Sha256Hash.FromBytes(new byte[31]), Throws.ArgumentException);

    /// <summary>The default value is the zero hash.</summary>
    [Test]
    public void DefaultIsZero()
    {
        Assert.That(default(Sha256Hash).ToString(), Is.EqualTo(new string('0', 64)));
        Assert.That(default(Sha256Hash), Is.EqualTo(Sha256Hash.FromBytes(new byte[32])));
    }

    /// <summary>Hashes order by their bytes.</summary>
    [Test]
    public void OrderFollowsBytes()
        => Assert.That(default(Sha256Hash).CompareTo(Sha256Hash.Parse(Hex)), Is.LessThan(0));
}
