// <copyright file="VectorRegenerationTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Manifest;

using MuDynasty.Launcher.TestKit;

/// <summary>Keeps the committed vectors and the generator in step.</summary>
[TestFixture]
public class VectorRegenerationTests
{
    /// <summary>Rewrites contracts/vectors/. Run it on purpose after a contract change.</summary>
    [Test]
    [Explicit("Rewrites the committed vectors.")]
    public void RewriteVectors() => VectorGenerator.Write(RepositoryPaths.Vectors);

    /// <summary>Regenerating the vectors does not change any byte.</summary>
    [Test]
    public void RegenerationChangesNoByte()
    {
        var generated = VectorGenerator.Generate();

        Assert.Multiple(() =>
        {
            foreach (var (name, bytes) in generated)
            {
                var path = Path.Combine(RepositoryPaths.Vectors, name);
                Assert.That(File.Exists(path), Is.True, name);
                Assert.That(File.Exists(path) ? File.ReadAllBytes(path) : [], Is.EqualTo(bytes), name);
            }
        });
        Assert.That(
            Directory.EnumerateFiles(RepositoryPaths.Vectors, "*", SearchOption.AllDirectories).Count(),
            Is.EqualTo(generated.Count));
    }
}
