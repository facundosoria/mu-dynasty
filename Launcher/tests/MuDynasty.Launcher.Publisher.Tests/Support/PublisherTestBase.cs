// <copyright file="PublisherTestBase.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Support;

/// <summary>Gives every test its own fixture.</summary>
public abstract class PublisherTestBase
{
    /// <summary>Gets the fixture of the running test.</summary>
    private protected PublisherFixture Fixture { get; private set; } = null!;

    /// <summary>Creates the fixture.</summary>
    [SetUp]
    public void CreateFixture() => this.Fixture = new PublisherFixture();

    /// <summary>Removes the folder of the fixture.</summary>
    [TearDown]
    public void RemoveFixture() => this.Fixture?.Dispose();
}
