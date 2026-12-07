// <copyright file="TestGroundsUpdateHelper.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;

/// <summary>
/// Ensures that Test Grounds exists and is assigned to every existing game server configuration.
/// </summary>
internal static class TestGroundsUpdateHelper
{
    /// <summary>
    /// Creates Test Grounds when it is absent and assigns it to all existing server configurations.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>A task which represents the asynchronous operation.</returns>
    internal static async ValueTask EnsureAppliedAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var map = gameConfiguration.Maps.FirstOrDefault(definition => definition.Number == TestGrounds.Number && definition.Discriminator == 0);
        if (map is null)
        {
            var initializer = new TestGrounds(context, gameConfiguration);
            initializer.Initialize();
            initializer.SetSafezoneMap();
            map = gameConfiguration.Maps.Single(definition => definition.Number == TestGrounds.Number && definition.Discriminator == 0);
        }

        var serverConfigurations = await context.GetAsync<GameServerConfiguration>().ConfigureAwait(false);
        foreach (var serverConfiguration in serverConfigurations)
        {
            if (!serverConfiguration.Maps.Any(definition => definition.Number == TestGrounds.Number && definition.Discriminator == 0))
            {
                serverConfiguration.Maps.Add(map);
            }
        }
    }
}
