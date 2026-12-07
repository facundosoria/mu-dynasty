// <copyright file="DependencyTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Architecture;

using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks the limits between the projects.</summary>
[TestFixture]
public class DependencyTests
{
    private static readonly string CorePath = typeof(LauncherCoreOptions).Assembly.Location;

    /// <summary>Core has no user interface, updater, cloud or publisher dependency.</summary>
    [Test]
    public void CoreReferencesOnlyWhatItMay()
    {
        var references = typeof(LauncherCoreOptions).Assembly.GetReferencedAssemblies().Select(name => name.Name!).ToList();

        Assert.That(references, Has.None.StartsWith("Presentation"));
        Assert.That(references, Has.None.StartsWith("System.Windows"));
        Assert.That(references, Has.None.EqualTo("WindowsBase"));
        Assert.That(references, Has.None.StartsWith("Velopack"));
        Assert.That(references, Has.None.StartsWith("AWSSDK"));
        Assert.That(references, Has.None.EqualTo("mud-publish"));
        Assert.That(references, Has.None.EqualTo("MuDynasty.Launcher.TestKit"));
    }

    /// <summary>Core only verifies signatures: it uses no private key type and no signing method.</summary>
    [Test]
    public void CoreContainsNoSigningCode()
    {
        using var stream = File.OpenRead(CorePath);
        using var file = new PEReader(stream);
        var metadata = file.GetMetadataReader();
        var types = metadata.TypeReferences
            .Select(handle => metadata.GetString(metadata.GetTypeReference(handle).Name))
            .ToList();
        var members = metadata.MemberReferences
            .Select(handle => metadata.GetString(metadata.GetMemberReference(handle).Name))
            .ToList();

        Assert.That(types, Has.Member("Ed25519"));
        Assert.That(types, Has.None.Contains("PrivateKey"));
        Assert.That(types, Has.None.Contains("Signer"));
        Assert.That(types, Has.None.Contains("KeyPairGenerator"));
        Assert.That(members, Has.Member("Verify"));
        Assert.That(members, Has.None.AnyOf("Sign", "SignPrehash", "GeneratePrivateKey", "GeneratePublicKey"));
    }

    /// <summary>No source project references the TestKit.</summary>
    [Test]
    public void SourceProjectsDoNotReferenceTheTestKit()
    {
        var projects = Directory.GetFiles(Path.Combine(RepositoryPaths.LauncherRoot, "src"), "*.csproj", SearchOption.AllDirectories);

        Assert.That(projects, Has.Length.EqualTo(3));
        Assert.That(projects.Select(File.ReadAllText), Has.None.Contains("TestKit"));
    }

    /// <summary>The production ring holds root keys only: no publishing and no test key.</summary>
    [Test]
    public void ProductionRingHasOnlyRootKeys()
    {
        var ids = TrustedKeyRing.Production.Keys.Select(key => key.KeyId).ToList();

        Assert.That(ids, Has.None.StartsWith("test-"));
        Assert.That(ids, Has.None.StartsWith("pub-"));
        Assert.That(ids, Has.None.StartsWith("exec-"));
        Assert.That(ids, Has.All.StartsWith("root-"));
        var testPublicKeys = TestKeys.All.Select(key => Convert.ToHexString(key.PublicKey.Span)).ToHashSet();
        Assert.That(
            TrustedKeyRing.Production.Keys.Where(key => testPublicKeys.Contains(Convert.ToHexString(key.PublicKey.Span))),
            Is.Empty);
    }

    /// <summary>
    /// The production ring is empty while a placeholder is left, and exactly root-1 and root-2 with two different keys
    /// once they are filled in.
    /// </summary>
    [Test]
    public void ProductionRingIsEmptyOrBothRoots()
    {
        var keys = TrustedKeyRing.Production.Keys;
        var source = File.ReadAllText(Path.Combine(
            RepositoryPaths.LauncherRoot, "src", "MuDynasty.Launcher.Core", "Security", "ProductionKeys.cs"));

        if (source.Contains("\"__MU_SETUP_ROOT_", StringComparison.Ordinal))
        {
            Assert.That(keys, Is.Empty);
            return;
        }

        Assert.Multiple(() =>
        {
            Assert.That(keys.Select(key => key.KeyId), Is.EquivalentTo(new[] { "root-1", "root-2" }));
            Assert.That(keys.Select(key => Convert.ToHexString(key.PublicKey.Span)).Distinct().Count(), Is.EqualTo(2));
        });
    }
}
