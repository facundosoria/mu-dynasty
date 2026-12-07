// <copyright file="Rfc8032Tests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Security;

using MuDynasty.Launcher.Core.Security;

/// <summary>Checks the verifier against RFC 8032.</summary>
[TestFixture]
public class Rfc8032Tests
{
    // RFC 8032 section 7.1, TEST 1: the message is empty.
    private static readonly byte[] PublicKey = Convert.FromHexString("d75a980182b10ab7d54bfed3c964073a0ee172f3daa62325af021a68f707511a");

    private static readonly byte[] Signature = Convert.FromHexString(
        "e5564300c360ac729086e2cc806e828a84877f1eb8e5d974d873e06522490155"
        + "5fb8821590a33bacc61e39701cf9b46bd25bf5f0595bbe24655141438e7a100b");

    private readonly Ed25519SignatureVerifier _verifier = new();

    /// <summary>The first test vector verifies.</summary>
    [Test]
    public void FirstVectorVerifies() => Assert.That(this._verifier.Verify(PublicKey, [], Signature), Is.True);

    /// <summary>Another message does not verify.</summary>
    [Test]
    public void OtherMessageFails() => Assert.That(this._verifier.Verify(PublicKey, [0], Signature), Is.False);

    /// <summary>A signature of a wrong length is simply invalid.</summary>
    /// <param name="length">The length.</param>
    [TestCase(0)]
    [TestCase(63)]
    [TestCase(65)]
    public void WrongSignatureLengthFails(int length)
    {
        var signature = new byte[length];
        Signature.AsSpan(0, Math.Min(length, Signature.Length)).CopyTo(signature);

        Assert.That(this._verifier.Verify(PublicKey, [], signature), Is.False);
    }

    /// <summary>A public key of a wrong length or without a point is simply invalid.</summary>
    /// <param name="length">The length.</param>
    /// <param name="fill">The value of every byte.</param>
    [TestCase(0, 0)]
    [TestCase(31, 1)]
    [TestCase(33, 1)]
    [TestCase(32, 255)]
    public void BadPublicKeyFails(int length, int fill)
    {
        var key = Enumerable.Repeat((byte)fill, length).ToArray();

        Assert.That(this._verifier.Verify(key, [], Signature), Is.False);
    }
}
