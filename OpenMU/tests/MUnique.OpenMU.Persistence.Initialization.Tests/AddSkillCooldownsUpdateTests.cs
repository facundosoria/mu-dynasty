// <copyright file="AddSkillCooldownsUpdateTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the update which brings the skill cooldowns to servers whose database already exists. Without it, the
/// cooldowns only reach brand new databases, and an existing server keeps skills which can be spammed.
/// </summary>
[TestFixture]
internal class AddSkillCooldownsUpdateTests
{
    /// <summary>
    /// Verifies the update is mandatory and registered under the expected version.
    /// </summary>
    [Test]
    public void UpdateIsMandatory()
    {
        var update = new AddSkillCooldownsUpdatePlugIn();

        Assert.That(update.IsMandatory, Is.True);
        Assert.That(update.Key, Is.EqualTo(new Guid("006E0730-98F2-4F33-9662-3BC171742FBB")));
        Assert.That(update.DataInitializationKey, Is.EqualTo(VersionSeasonSix.DataInitialization.Id));
    }

    /// <summary>
    /// Verifies that the cooldown updates write exactly the cooldowns which a freshly created database gets from the
    /// skill initializer. If the two ever drift apart, an updated server plays by different rules than a new one.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask UpdateProducesTheSameCooldownsAsTheInitializerAsync()
    {
        var (context, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);
        var seeded = configuration.Skills.ToDictionary(s => s.Number, s => s.CooldownSeconds);

        // An existing database has the new column, but everything in it is still zero.
        foreach (var skill in configuration.Skills)
        {
            skill.CooldownSeconds = 0;
        }

        await new AddSkillCooldownsUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await new AddTeleportCooldownUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(seeded.Values.Any(c => c > 0), Is.True, "The initializer should seed at least one cooldown.");
            foreach (var skill in configuration.Skills)
            {
                Assert.That(skill.CooldownSeconds, Is.EqualTo(seeded[skill.Number]), $"Cooldown of skill {skill.Number} ({skill.Name}).");
            }
        });
    }

    /// <summary>
    /// Verifies the values which the balance actually depends on: Ice Arrow gets its eight seconds, the skills
    /// which declared their cooldown in minutes keep the same duration in seconds, and everything else stays free.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask CooldownsAreExpressedInSecondsAsync()
    {
        var (_, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(GetCooldown(configuration, SkillNumber.IceArrow), Is.EqualTo(8));
            Assert.That(GetCooldown(configuration, SkillNumber.Stun), Is.EqualTo(4 * 60));
            Assert.That(GetCooldown(configuration, SkillNumber.AbolishMagic), Is.EqualTo(8 * 60));
            Assert.That(GetCooldown(configuration, SkillNumber.SpellofPursuit), Is.EqualTo(10 * 60));
            Assert.That(GetCooldown(configuration, SkillNumber.CancelStun), Is.EqualTo(2 * 60));
            Assert.That(GetCooldown(configuration, SkillNumber.TripleShot), Is.EqualTo(0), "A regular attack skill must stay without a cooldown.");
        });
    }

    /// <summary>
    /// Verifies that the master skill which replaces Ice Arrow carries its cooldown. Once the strengthener is
    /// learned, the base skill disappears from the skill list, so a strengthener without a cooldown would mean
    /// that mastering the skill removes the cooldown.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async ValueTask MasterSkillCarriesTheCooldownOfTheSkillItReplacesAsync()
    {
        var (context, configuration) = await CreateSeason6ConfigurationAsync().ConfigureAwait(false);

        Assert.That(GetCooldown(configuration, SkillNumber.IceArrowStrengthener), Is.EqualTo(8), "Fresh database.");

        foreach (var skill in configuration.Skills)
        {
            skill.CooldownSeconds = 0;
        }

        await new AddSkillCooldownsUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.That(GetCooldown(configuration, SkillNumber.IceArrowStrengthener), Is.EqualTo(8), "Updated database.");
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
