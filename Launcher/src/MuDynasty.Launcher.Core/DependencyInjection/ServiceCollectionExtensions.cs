// <copyright file="ServiceCollectionExtensions.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.DependencyInjection;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using MuDynasty.Launcher.Core.Apply;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Hashing;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Planning;
using MuDynasty.Launcher.Core.Scanning;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.Core.Transfer;
using MuDynasty.Launcher.Core.Workflow;

/// <summary>Registers the engine of the launcher.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers every service of Core. The application registers logging. A <see cref="TimeProvider"/> or a
    /// <see cref="TrustedKeyRing"/> which is registered before stays; the defaults are the clock of the system and
    /// <see cref="TrustedKeyRing.Production"/>.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="options">The options.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddLauncherCore(this IServiceCollection services, LauncherCoreOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);

        services.TryAddSingleton(options);
        services.TryAddSingleton(options.Limits);
        services.TryAddSingleton(new InstallLayout(options.InstallRoot));
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(TrustedKeyRing.Production);

        // Documents and their keys.
        services.TryAddSingleton(provider => KeysReaderFactory.Create(provider.GetRequiredService<TrustedKeyRing>(), options.Limits));
        services.TryAddSingleton(provider => ManifestReaderFactory.Create(provider.GetRequiredService<TrustedKeyRing>(), options.Limits));
        services.TryAddSingleton<IFileHasher, FileHasher>();

        // One client for every request. It does not follow redirections; every address is checked first.
        services.TryAddSingleton(_ => new LauncherHttpClient(options.Transfer));

        // The update engine. IApplyFaultInjector is for tests and never registered here.
        services.TryAddSingleton<ILauncherStateStore, JsonLauncherStateStore>();
        services.TryAddSingleton<ILocalIndexStore, JsonLocalIndexStore>();
        services.TryAddSingleton<IManifestProvider>(provider => new ManifestProvider(
            provider.GetRequiredService<LauncherHttpClient>().Client,
            options,
            provider.GetRequiredService<InstallLayout>(),
            provider.GetRequiredService<ILauncherStateStore>(),
            provider.GetRequiredService<IKeysReader>(),
            provider.GetRequiredService<IManifestReader>(),
            provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<ILogger<ManifestProvider>>()));
        services.TryAddSingleton<IFileScanner, FileScanner>();
        services.TryAddSingleton<IUpdatePlanner, UpdatePlanner>();
        services.TryAddSingleton<IBandwidthLimiter>(provider => new TokenBucketBandwidthLimiter(
            provider.GetRequiredService<TimeProvider>(),
            options.Transfer.MaxBytesPerSecond));
        services.TryAddSingleton<IDiskSpaceProbe, DiskSpaceProbe>();
        services.TryAddSingleton<IUpdateDownloader>(provider => new UpdateDownloader(
            provider.GetRequiredService<LauncherHttpClient>().Client,
            options,
            provider.GetRequiredService<InstallLayout>(),
            provider.GetRequiredService<IBandwidthLimiter>(),
            provider.GetRequiredService<IFileHasher>(),
            provider.GetRequiredService<IDiskSpaceProbe>(),
            provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<ILogger<UpdateDownloader>>()));
        services.TryAddSingleton<IUpdateApplier>(provider => new JournaledUpdateApplier(
            provider.GetRequiredService<InstallLayout>(),
            provider.GetRequiredService<ILocalIndexStore>(),
            provider.GetRequiredService<IGameProcessDetector>(),
            provider.GetRequiredService<IFileHasher>(),
            provider.GetRequiredService<ILogger<JournaledUpdateApplier>>()));

        // Integrity.
        services.TryAddSingleton<IExtraFileInspector, ExtraFileInspector>();
        services.TryAddSingleton<IQuarantine>(provider => new FolderQuarantine(provider.GetRequiredService<TimeProvider>()));
        services.TryAddSingleton<IProcessSnapshotProvider, SystemProcessSnapshotProvider>();
        services.TryAddSingleton<IProcessInspector, ProcessInspector>();
        services.TryAddSingleton<IAuthenticodeVerifier>(_ => new AuthenticodeVerifier());

        // The game.
        services.TryAddSingleton<IGameConfigStore>(provider => new IniGameConfigStore(
            Path.Combine(provider.GetRequiredService<InstallLayout>().GameDirectory, IniGameConfigStore.TemplateFileName)));
        services.TryAddSingleton<IServerStatusProbe>(provider => new ServerStatusProbe(
            provider.GetRequiredService<LauncherHttpClient>().Client,
            options,
            provider.GetRequiredService<ILogger<ServerStatusProbe>>()));
        services.TryAddSingleton<IGameProcessDetector, GameProcessDetector>();
        services.TryAddSingleton<IGameLauncher, VerifiedGameLauncher>();

        services.TryAddSingleton<ILauncherWorkflow, LauncherWorkflow>();
        return services;
    }
}
