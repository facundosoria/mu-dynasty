// <copyright file="DisableGensPlugInsUpdateTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Gens;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests that the plug-ins of the gens system are deactivated, in new and in existing databases.
/// </summary>
[TestFixture]
internal class DisableGensPlugInsUpdateTest
{
    private static readonly Type[] GensPlugInTypes =
    [
        typeof(GensFeaturePlugIn),
        typeof(GensBattleZonePlugIn),
        typeof(GensMembershipPlugIn),
        typeof(GensRankingPlugIn),
        typeof(GensRelationshipRulesPlugIn),
    ];

    /// <summary>
    /// Tests that every plug-in of the gens namespace is covered by these tests.
    /// </summary>
    [Test]
    public void AllGensPlugInsAreCovered()
    {
        var plugInTypes = typeof(GensFeaturePlugIn).Assembly.GetTypes()
            .Where(type => type.Namespace == typeof(GensFeaturePlugIn).Namespace
                           && type.IsDefined(typeof(PlugInAttribute), false));

        Assert.That(plugInTypes, Is.EquivalentTo(GensPlugInTypes));
    }

    /// <summary>
    /// Tests that a new season 6 database has the gens plug-ins deactivated.
    /// </summary>
    [Test]
    public async Task NewDatabaseHasGensDeactivatedAsync()
    {
        var (context, gameConfiguration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);
        using var _ = context;

        foreach (var type in GensPlugInTypes)
        {
            Assert.That(GetPlugInConfiguration(gameConfiguration, type).IsActive, Is.False, type.Name);
        }
    }

    /// <summary>
    /// Tests that the update deactivates the gens plug-ins of an existing database, leaves the other plug-ins as they are,
    /// and can be applied twice.
    /// </summary>
    [Test]
    public async Task UpdateDeactivatesGensOfExistingDatabaseAsync()
    {
        var (context, gameConfiguration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);
        using var _ = context;
        foreach (var type in GensPlugInTypes)
        {
            GetPlugInConfiguration(gameConfiguration, type).IsActive = true;
        }

        var otherStates = OtherStates();

        var update = new DisableGensPlugInsUpdatePlugIn();
        await update.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);

        foreach (var type in GensPlugInTypes)
        {
            Assert.That(GetPlugInConfiguration(gameConfiguration, type).IsActive, Is.False, type.Name);
        }

        Assert.That(OtherStates(), Is.EqualTo(otherStates));

        List<(Guid TypeId, bool IsActive)> OtherStates() => gameConfiguration.PlugInConfigurations
            .Where(configuration => GensPlugInTypes.All(type => type.GUID != configuration.TypeId))
            .Select(configuration => (configuration.TypeId, configuration.IsActive))
            .ToList();
    }

    private static PlugInConfiguration GetPlugInConfiguration(GameConfiguration gameConfiguration, Type type)
        => gameConfiguration.PlugInConfigurations.Single(configuration => configuration.TypeId == type.GUID);

    private static async Task<(IContext Context, GameConfiguration GameConfiguration)> CreateSeason6ConfigurationAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);

        var context = contextProvider.CreateNewContext();
        var gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        return (context, gameConfiguration);
    }
}
