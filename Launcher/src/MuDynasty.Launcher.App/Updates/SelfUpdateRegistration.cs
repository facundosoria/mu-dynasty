// <copyright file="SelfUpdateRegistration.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.SelfUpdate;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Transfer;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>Registers the self update of the launcher.</summary>
internal static class SelfUpdateRegistration
{
    /// <summary>
    /// Adds the self update after the engine: <see cref="ILauncherWorkflow"/> becomes the workflow of the engine
    /// with the self update of Velopack, and <see cref="IManifestProvider"/> remembers its latest manifest.
    /// </summary>
    /// <param name="services">The services, with the engine already registered.</param>
    /// <param name="args">The command line.</param>
    /// <param name="debugBuild">Whether options for developers are accepted.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddLauncherSelfUpdate(this IServiceCollection services, IReadOnlyList<string> args, bool debugBuild)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(args);
        var developerFeed = DeveloperFeed.Parse(args, debugBuild);
        var engine = services.LastOrDefault(service => service.ServiceType == typeof(ILauncherWorkflow))?.ImplementationType
            ?? throw new InvalidOperationException("The engine has to be registered before the self update.");

        var manifests = services.LastOrDefault(service => service.ServiceType == typeof(IManifestProvider))?.ImplementationFactory
            ?? throw new InvalidOperationException("The engine has to be registered before the self update.");
        services.AddSingleton(provider => new RememberingManifestProvider((IManifestProvider)manifests(provider)));
        services.Replace(ServiceDescriptor.Singleton<IManifestProvider>(
            provider => provider.GetRequiredService<RememberingManifestProvider>()));

        services.TryAddSingleton<ILauncherUpdateGate, LauncherUpdateGate>();
        services.TryAddSingleton<IUpdateEngineFactory>(provider => new VelopackUpdateEngineFactory(
            developerFeed, limits: provider.GetRequiredService<LauncherCoreOptions>().Limits));
        services.TryAddSingleton<PackagePublisherCheck>();
        services.TryAddSingleton<IUpdateNotifier, MessageBoxUpdateNotifier>();
        services.TryAddSingleton<ILauncherSelfUpdater>(provider => new VelopackLauncherUpdater(
            provider.GetRequiredService<IManifestProvider>(),
            provider.GetRequiredService<ILauncherUpdateGate>(),
            provider.GetRequiredService<IUpdateEngineFactory>(),
            provider.GetRequiredService<IFileHasher>(),
            provider.GetRequiredService<PackagePublisherCheck>(),
            provider.GetRequiredService<LauncherCoreOptions>(),
            provider.GetRequiredService<IBandwidthLimiter>(),
            args,
            provider.GetRequiredService<ILogger<VelopackLauncherUpdater>>()));

        // The container owns the workflow of the engine, so that it is disposed with the application.
        services.AddSingleton(engine);
        services.Replace(ServiceDescriptor.Singleton<ILauncherWorkflow>(provider => new SelfUpdatingWorkflow(
            (ILauncherWorkflow)provider.GetRequiredService(engine),
            provider.GetRequiredService<ILauncherSelfUpdater>(),
            provider.GetRequiredService<IUpdateNotifier>(),
            provider.GetRequiredService<RememberingManifestProvider>())));
        return services;
    }
}
