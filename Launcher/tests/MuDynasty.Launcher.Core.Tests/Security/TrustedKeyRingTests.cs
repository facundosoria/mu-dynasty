// <copyright file="TrustedKeyRingTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Security;

using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks the key ring and the signature domains.</summary>
[TestFixture]
public class TrustedKeyRingTests
{
    /// <summary>Keys are found by their id.</summary>
    [Test]
    public void KeyIsFoundById()
    {
        Assert.That(TestKeys.RootRing.TryGet(TestKeys.Root2.KeyId, out var key), Is.True);
        Assert.That(key.PublicKey.ToArray(), Is.EqualTo(TestKeys.Root2.PublicKey.ToArray()));
        Assert.That(TestKeys.RootRing.TryGet(TestKeys.Exec.KeyId, out _), Is.False);
        Assert.That(TestKeys.RootRing.Keys, Has.Count.EqualTo(2));
    }

    /// <summary>A duplicate id is refused.</summary>
    [Test]
    public void DuplicateIdThrows()
        => Assert.That(
            () => new TrustedKeyRing([TestKeys.Root1.ToTrustedKey(), TestKeys.Root1.ToTrustedKey()]),
            Throws.ArgumentException);

    /// <summary>A key of a wrong length is refused.</summary>
    [Test]
    public void WrongLengthThrows()
        => Assert.That(() => new TrustedKeyRing([new TrustedKey("root-x", new byte[31])]), Throws.ArgumentException);

    /// <summary>A missing key in the list is refused as a null argument.</summary>
    [Test]
    public void NullKeyThrows()
        => Assert.That(
            () => new TrustedKeyRing([TestKeys.Root1.ToTrustedKey(), null!]),
            Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("keys"));

    /// <summary>A key id which a keys document could not carry is refused.</summary>
    /// <param name="keyId">The key id.</param>
    [TestCase(null)]
    [TestCase("")]
    [TestCase("a")]
    [TestCase("-root")]
    [TestCase("Root-1")]
    [TestCase("root 1")]
    [TestCase("root-1\n")]
    [TestCase("abcdefghijklmnopqrstuvwxyz0123456")]
    public void BadKeyIdThrows(string? keyId)
        => Assert.That(() => new TrustedKeyRing([new TrustedKey(keyId!, TestKeys.Root1.PublicKey)]), Throws.ArgumentException);

    /// <summary>Changing the given bytes afterwards does not change the trusted key.</summary>
    [Test]
    public void KeyBytesAreCopied()
    {
        var bytes = TestKeys.Root1.PublicKey.ToArray();
        var ring = new TrustedKeyRing([new TrustedKey("root-x", bytes)]);
        bytes[0] ^= 1;

        Assert.That(ring.Keys.Single().PublicKey.ToArray(), Is.EqualTo(TestKeys.Root1.PublicKey.ToArray()));
    }

    /// <summary>The domains end with a zero byte and prefix the payload.</summary>
    [Test]
    public void DomainsPrefixThePayload()
    {
        Assert.That(SignatureDomain.BuildManifestMessage([7]), Is.EqualTo("mu-dynasty/manifest/v1\0\a"u8.ToArray()));
        Assert.That(SignatureDomain.BuildKeysMessage([7]), Is.EqualTo("mu-dynasty/keys/v1\0\a"u8.ToArray()));
        Assert.That(SignatureDomain.ManifestV1.Length, Is.EqualTo(23));
    }
}
