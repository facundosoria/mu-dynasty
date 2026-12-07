// <copyright file="PublisherDependencyTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Architecture;

/// <summary>Checks the publisher skeleton.</summary>
[TestFixture]
public class PublisherDependencyTests
{
    private static readonly System.Reflection.Assembly Publisher = typeof(Program).Assembly;

    /// <summary>The publisher is the mud-publish program and prints its version.</summary>
    [Test]
    public void PublisherPrintsItsVersion()
    {
        var original = Console.Out;
        using var output = new StringWriter();
        Console.SetOut(output);
        try
        {
            Assert.That(Program.Main(), Is.Zero);
        }
        finally
        {
            Console.SetOut(original);
        }

        Assert.That(Publisher.GetName().Name, Is.EqualTo("mud-publish"));
        Assert.That(output.ToString(), Does.StartWith("mud-publish 0.1.0"));
    }

    /// <summary>The contracts are embedded so that the publisher can validate what it signs.</summary>
    [Test]
    public void SchemasAreEmbedded()
        => Assert.That(
            Publisher.GetManifestResourceNames(),
            Is.SupersetOf(new[] { "contracts/envelope.schema.json", "contracts/keys.schema.json", "contracts/manifest.schema.json" }));

    /// <summary>The publisher references neither the application nor the TestKit.</summary>
    [Test]
    public void PublisherReferencesNeitherAppNorTestKit()
    {
        var references = Publisher.GetReferencedAssemblies().Select(name => name.Name!).ToList();

        Assert.That(references, Has.None.EqualTo("MuDynasty.Launcher.App"));
        Assert.That(references, Has.None.EqualTo("MuDynasty.Launcher.TestKit"));
    }
}
