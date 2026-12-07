// <copyright file="FileHasherTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Hashing;

using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks the file hasher with known hashes.</summary>
[TestFixture]
public class FileHasherTests
{
    private const int ThreeMebibytes = 3 * 1024 * 1024;

    /// <summary>Known hashes of files of 0 bytes, 1 byte and 3 MiB (larger than the buffer).</summary>
    /// <param name="length">The length; the content is zero bytes.</param>
    /// <param name="expected">The SHA-256.</param>
    /// <returns>The task.</returns>
    [TestCase(0, "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855")]
    [TestCase(1, "6e340b9cffb37a989ca544e6bb780a2c78901d3fb33738768511a30617afa01d")]
    [TestCase(ThreeMebibytes, "bbd05cf6097ac9b1f89ea29d2542c1b7b67ee46848393895f5a9e43fa1f621e5")]
    public async Task KnownHashAsync(int length, string expected)
    {
        using var install = new TempInstall([("file.bin", new byte[length])]);
        var hasher = new FileHasher();

        var fromFile = await hasher.HashFileAsync(install.GamePath("file.bin"), CancellationToken.None).ConfigureAwait(false);
        using var stream = new MemoryStream(new byte[length]);
        var fromStream = await hasher.HashStreamAsync(stream, CancellationToken.None).ConfigureAwait(false);

        Assert.That(fromFile.ToString(), Is.EqualTo(expected));
        Assert.That(fromStream, Is.EqualTo(fromFile));
    }

    /// <summary>A file which another reader holds open can still be hashed.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task OpenFileCanBeHashedAsync()
    {
        using var install = new TempInstall([("file.bin", [1, 2, 3])]);
        using var reader = new FileStream(install.GamePath("file.bin"), FileMode.Open, FileAccess.Read, FileShare.Read);

        var hash = await new FileHasher().HashFileAsync(reader.Name, CancellationToken.None).ConfigureAwait(false);

        Assert.That(hash.ToString(), Is.EqualTo("039058c6f2c0cb492c533b0a4d14ef77cc0f78abccced5287d84a1a2011cfb81"));
    }

    /// <summary>Cancelling stops the hashing.</summary>
    [Test]
    public void CancellationIsHonored()
    {
        using var stream = new MemoryStream(new byte[10]);

        Assert.That(
            async () => await new FileHasher().HashStreamAsync(stream, new CancellationToken(true)).ConfigureAwait(false),
            Throws.InstanceOf<OperationCanceledException>());
    }
}
