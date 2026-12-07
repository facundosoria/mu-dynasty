// <copyright file="AddTeleportCooldownUpdateTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the cooldown of the Teleport and Teleport Ally skills on new and existing databases.
/// </summary>
[TestFixture]
internal class AddTeleportCooldownUpdateTests
{
    /// <summary>
    /// Verifies the update is mandatory, like the one which added the other cooldowns.
    /// </summary>
    [Test]
    public void UpdateIsMandatory()
    {
        var update = new AddTeleportCooldownUpdatePlugIn();

        Assert.That(update.IsMandatory, Is.True);
        Assert.That(update.DataInitializationKey, Is.EqualTo(VersionSeasonSix.DataInitialization.Id));
    }

    /// <summary>
    /// Verifies that a freshly created database already has the cooldowns.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask NewDatabaseHasTeleportCooldownsAsync()
    {
        var (_, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(GetCooldown(configuration, SkillNumber.Teleport), Is.EqualTo(2));
            Assert.That(GetCooldown(configuration, SkillNumber.TeleportAlly), Is.EqualTo(2));
        });
    }

    /// <summary>
    /// Verifies that the update gives both skills the cooldown on an existing database, changes no other skill,
    /// and can be applied a second time without changing anything.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateAddsTeleportCooldownsToExistingDatabaseAsync()
    {
        var (context, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);
        var expected = configuration.Skills.ToDictionary(s => s.Number, s => s.CooldownSeconds);
        configuration.Skills.First(s => s.Number == (short)SkillNumber.Teleport).CooldownSeconds = 0;
        configuration.Skills.First(s => s.Number == (short)SkillNumber.TeleportAlly).CooldownSeconds = 0;

        var update = new AddTeleportCooldownUpdatePlugIn();
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(GetCooldown(configuration, SkillNumber.Teleport), Is.EqualTo(2));
            Assert.That(GetCooldown(configuration, SkillNumber.TeleportAlly), Is.EqualTo(2));
            foreach (var skill in configuration.Skills)
            {
                Assert.That(skill.CooldownSeconds, Is.EqualTo(expected[skill.Number]), $"Cooldown of skill {skill.Number} ({skill.Name}).");
            }
        });
    }

    private static double GetCooldown(GameConfiguration configuration, SkillNumber skillNumber)
    {
        return configuration.Skills.First(s => s.Number == (short)skillNumber).CooldownSeconds;
    }

    private static async ValueTask<(IContext Context, GameConfiguration Configuration)> CreateSeason6ConfigurationAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        return (context, configuration);
    }
}
