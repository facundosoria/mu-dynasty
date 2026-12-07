// <copyright file="VectorTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Manifest;

using System.Text.Json;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks the committed vectors of contracts/vectors/.</summary>
[TestFixture]
public class VectorTests
{
    private const int ExpectedVectorCount = 51;

    /// <summary>Each vector gives exactly the expected result.</summary>
    /// <param name="file">The vector file.</param>
    /// <param name="type">The document type.</param>
    /// <param name="expected">"valid" or the rejection reason.</param>
    /// <param name="keyId">The signer of a valid vector.</param>
    /// <param name="minimum">The minimum sequence or version.</param>
    [TestCaseSource(nameof(Vectors))]
    public void VectorGivesExpectedResult(string file, string type, string expected, string? keyId, long minimum)
    {
        var bytes = File.ReadAllBytes(Path.Combine(RepositoryPaths.Vectors, file));
        if (type == "keys")
        {
            AssertKeys(bytes, expected, keyId, minimum);
        }
        else
        {
            AssertManifest(bytes, expected, keyId, minimum);
        }
    }

    /// <summary>The index lists every vector file and no other.</summary>
    [Test]
    public void IndexListsEveryVectorFile()
    {
        var listed = Vectors().Select(data => (string)data.Arguments[0]!).ToList();
        var present = Directory.EnumerateFiles(RepositoryPaths.Vectors, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(RepositoryPaths.Vectors, path).Replace('\\', '/'))
            .Where(name => name != VectorGenerator.IndexFile);

        Assert.That(present, Is.EquivalentTo(listed));
        Assert.That(listed, Has.Count.EqualTo(ExpectedVectorCount));
    }

    /// <summary>The index publishes the test root keys.</summary>
    [Test]
    public void IndexPublishesTheRootKeys()
    {
        using var index = ReadIndex();
        var roots = index.RootElement.GetProperty("rootKeys").EnumerateArray()
            .Select(root => root.GetProperty("publicKey").GetString());

        Assert.That(roots, Is.EqualTo(new[] { TestKeys.Root1, TestKeys.Root2 }.Select(key => Convert.ToBase64String(key.PublicKey.Span))));
    }

    /// <summary>An envelope of exactly 16 MiB is accepted.</summary>
    [Test]
    public void LargestEnvelopeIsAccepted()
    {
        var bytes = new byte[new LauncherLimits().MaxEnvelopeBytes];
        Array.Fill(bytes, (byte)' ');
        File.ReadAllBytes(Path.Combine(RepositoryPaths.Vectors, "valid-minimal.json")).CopyTo(bytes, 0);

        Assert.That(Reader().Read(bytes, Options(0), Keys()).KeyId, Is.EqualTo(TestKeys.PubStable.KeyId));
    }

    /// <summary>An envelope one byte over 16 MiB is rejected before it is parsed.</summary>
    [Test]
    public void OversizedEnvelopeIsRejected()
    {
        var limits = new LauncherLimits();
        var bytes = new byte[limits.MaxEnvelopeBytes + 1];

        var exception = Assert.Throws<ManifestRejectedException>(() => Reader().Read(bytes, Options(0), Keys()));

        Assert.That(exception!.Reason, Is.EqualTo(ManifestRejectionReason.EnvelopeTooLarge));
    }

    private static IEnumerable<TestCaseData> Vectors()
    {
        using var index = ReadIndex();
        foreach (var vector in index.RootElement.GetProperty("vectors").EnumerateArray())
        {
            var file = vector.GetProperty("file").GetString()!;
            var keyId = vector.TryGetProperty("keyId", out var signer) ? signer.GetString() : null;
            var minimum = 0L;
            if (vector.TryGetProperty("minimumSequence", out var value) || vector.TryGetProperty("minimumVersion", out value))
            {
                minimum = value.GetInt64();
            }

            var type = vector.GetProperty("type").GetString();
            var expected = vector.GetProperty("expected").GetString();
            yield return new TestCaseData(file, type, expected, keyId, minimum).SetArgDisplayNames(file);
        }
    }

    private static JsonDocument ReadIndex()
        => JsonDocument.Parse(File.ReadAllBytes(Path.Combine(RepositoryPaths.Vectors, VectorGenerator.IndexFile)));

    private static IManifestReader Reader() => ManifestReaderFactory.Create(TestKeys.RootRing, new LauncherLimits());

    private static ManifestReadOptions Options(long minimum) => new(ManifestChannel.Stable, minimum, TestClock.Now, TestClock.Tolerance);

    private static VerifiedKeys Keys()
        => KeysReaderFactory.Create(TestKeys.RootRing, new LauncherLimits()).Read(
            File.ReadAllBytes(Path.Combine(RepositoryPaths.Vectors, VectorGenerator.KeysFile)),
            new KeysReadOptions(0, TestClock.Now, TestClock.Tolerance));

    private static void AssertManifest(byte[] bytes, string expected, string? keyId, long minimum)
    {
        if (expected == "valid")
        {
            var verified = Reader().Read(bytes, Options(minimum), Keys());
            Assert.That(verified.KeyId, Is.EqualTo(keyId));
            Assert.That(verified.EnvelopeBytes.ToArray(), Is.EqualTo(bytes));
            return;
        }

        var exception = Assert.Throws<ManifestRejectedException>(() => Reader().Read(bytes, Options(minimum), Keys()));
        Assert.That(exception!.Reason.ToString(), Is.EqualTo(expected), exception.Detail);
    }

    private static void AssertKeys(byte[] bytes, string expected, string? rootKeyId, long minimum)
    {
        var reader = KeysReaderFactory.Create(TestKeys.RootRing, new LauncherLimits());
        var options = new KeysReadOptions(minimum, TestClock.Now, TestClock.Tolerance);
        if (expected == "valid")
        {
            Assert.That(reader.Read(bytes, options).RootKeyId, Is.EqualTo(rootKeyId));
            return;
        }

        var exception = Assert.Throws<KeysRejectedException>(() => reader.Read(bytes, options));
        Assert.That(exception!.Reason.ToString(), Is.EqualTo(expected), exception.Detail);
    }
}
