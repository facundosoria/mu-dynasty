// <copyright file="AppServices.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Composition;

using System.IO;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MuDynasty.Launcher.App.DesignTime;
using MuDynasty.Launcher.App.Settings;
using MuDynasty.Launcher.App.Updates;
using MuDynasty.Launcher.App.ViewModels;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.DependencyInjection;
using MuDynasty.Launcher.Core.Launch;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Core.Workflow;
using Serilog.Extensions.Logging;

/// <summary>Composes the services of the application.</summary>
public static partial class AppServices
{
    // Until the first publication there is nothing older to refuse.
    private const long CompiledMinimumSequence = 0;
    private const long CompiledMinimumKeysVersion = 0;

    // A developer server installs apart, so that its versions never mix with the ones of the player.
    private const string DevInstallSuffix = " Dev";

    /// <summary>
    /// Builds the service provider. "--demo" registers fake data; without it the engine of Core is registered.
    /// Demo options which cannot be read never throw: with "--demo" the application reports them and leaves,
    /// without it they are ignored, so that a stray argument never stops a player. The options of a developer
    /// server are different, because they change what is trusted: when they are refused, the application reports
    /// them and leaves.
    /// </summary>
    /// <param name="args">The command line arguments.</param>
    /// <returns>The service provider.</returns>
    public static IServiceProvider Build(string[] args) => Build(args, AppEnvironment.Current);

    /// <summary>Builds the service provider for an environment.</summary>
    /// <param name="args">The command line arguments.</param>
    /// <param name="environment">The build and the folders.</param>
    /// <returns>The service provider.</returns>
    internal static IServiceProvider Build(string[] args, AppEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(args);
        DemoOptions options;
        string? ignored = null;
        try
        {
            options = DemoOptions.Parse(args);
        }
        catch (ArgumentException exception) when (args.Contains("--demo"))
        {
            options = DemoOptions.None with { Error = exception.Message };
        }
        catch (ArgumentException exception)
        {
            options = DemoOptions.None;
            ignored = exception.Message;
        }

        DevServerOptions? developer = null;
        try
        {
            developer = DevServerOptions.Parse(args, environment.DebugBuild);
        }
        catch (ArgumentException exception)
        {
            options = options with { Error = exception.Message };
        }

        // An unfinished Release build ends like a refused option: the reason on the error output, exit code 2.
        if (!options.Demo && options.Error is null)
        {
            try
            {
                EnsureConfigured(environment);
            }
            catch (InvalidOperationException exception)
            {
                options = options with { Error = exception.Message };
            }
        }

        var services = new ServiceCollection();
        services.AddSingleton(options);
        services.AddSingleton(TimeProvider.System);
        if (options.Demo || options.Error is not null)
        {
            AddDemo(services, options);
        }
        else
        {
            AddEngine(services, developer, environment, args);
        }

        var provider = services.BuildServiceProvider();
        if (provider.GetRequiredService<ILauncherSettingsStore>() is LauncherSettingsStore settings)
        {
            LogSettings(provider, settings);
        }

        if (ignored is not null)
        {
            LogIgnoredOptions(provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(AppServices)), ignored);
        }

        return provider;
    }

    /// <summary>Refuses, outside a Debug build, any trust which is only meant for tests and developers.</summary>
    /// <param name="debugBuild">Whether options for developers are accepted.</param>
    /// <param name="endpoints">Where the engine would connect to.</param>
    /// <param name="roots">The root keys which the engine would trust.</param>
    /// <exception cref="InvalidOperationException">
    /// When a Release build would allow http on loopback or trust other keys than the ones built into it.
    /// </exception>
    internal static void EnsureProductionTrust(bool debugBuild, LauncherEndpoints endpoints, TrustedKeyRing roots)
    {
        if (debugBuild)
        {
            return;
        }

        if (endpoints.AllowLoopbackHttp)
        {
            throw new InvalidOperationException("Loopback http is not allowed outside a Debug build.");
        }

        if (!ReferenceEquals(roots, TrustedKeyRing.Production))
        {
            throw new InvalidOperationException("Only the production root keys are trusted outside a Debug build.");
        }
    }

    /// <summary>
    /// Refuses, outside a Debug build, a launcher which was built before the account of its releases and its root
    /// keys were filled in. Refusing at the start, before anything is written, shows it on the first try of whoever
    /// built it, so that such a launcher never reaches a player.
    /// </summary>
    /// <param name="environment">The build and the folders.</param>
    /// <exception cref="InvalidOperationException">
    /// When a Release build holds no GitHub account or no root keys.
    /// </exception>
    internal static void EnsureConfigured(AppEnvironment environment)
    {
        if (environment.DebugBuild)
        {
            return;
        }

        var missing = new List<string>();
        if (!LauncherDefaults.IsReleasesOwner(environment.ReleasesOwner))
        {
            missing.Add($"{nameof(LauncherDefaults)}.{nameof(LauncherDefaults.ReleasesOwner)}");
        }

        if (!environment.HasRootKeys)
        {
            missing.Add("ProductionKeys.Roots");
        }

        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                $"This Release build is not configured: fill in {string.Join(" and ", missing)} (MU_SETUP, "
                + "docs/puesta-en-marcha.md) and build again.");
        }
    }

    /// <summary>Registers the engine, after checking what it would trust.</summary>
    /// <param name="services">The services.</param>
    /// <param name="developer">The developer server, if one is used.</param>
    /// <param name="environment">The build and the folders.</param>
    /// <param name="args">The command line, for the self update.</param>
    /// <exception cref="InvalidOperationException">
    /// When a Release build is given a developer server or is not configured.
    /// </exception>
    internal static void AddEngine(
        ServiceCollection services, DevServerOptions? developer, AppEnvironment environment, string[]? args = null)
    {
        var endpoints = developer?.Endpoints ?? LauncherDefaults.Endpoints;
        var roots = developer is null
            ? TrustedKeyRing.Production
            : new TrustedKeyRing(TrustedKeyRing.Production.Keys.Append(developer.RootKey));
        EnsureProductionTrust(environment.DebugBuild, endpoints, roots);
        EnsureConfigured(environment);

        var folder = LauncherDefaults.InstallFolderName + (developer is null ? string.Empty : DevInstallSuffix);
        var settings = new LauncherSettingsStore(Path.Combine(environment.LocalApplicationData, folder));
        services.AddLogging();
        services.AddSingleton<ILoggerProvider>(_ => new SerilogLoggerProvider(LauncherLog.Create(settings.LogsFolder), dispose: true));
        services.AddSingleton<ILauncherSettingsStore>(settings);
        services.AddSingleton(LauncherDefaults.Links);
        services.AddSingleton(roots);

        var version = typeof(AppServices).Assembly.GetName().Version!;
        services.AddLauncherCore(new LauncherCoreOptions(
            endpoints,
            new TransferOptions(MaxBytesPerSecond: settings.Read().MaxBytesPerSecond),
            new LauncherLimits(),
            settings.Channel,
            settings.InstallRoot,
            CompiledMinimumSequence,
            version,
            developer?.KeysUrls ?? LauncherDefaults.KeysUrls,
            CompiledMinimumKeysVersion,
            []));
        services.AddLauncherSelfUpdate(args ?? [], environment.DebugBuild);
    }

    private static void AddDemo(ServiceCollection services, DemoOptions options)
    {
        services.AddLogging();
        services.AddSingleton(new LauncherLinks(null, null));
        services.AddSingleton<ILauncherWorkflow>(provider =>
            new FakeLauncherWorkflow(provider.GetRequiredService<TimeProvider>(), options.Phase));
        services.AddSingleton<IGameConfigStore, FakeGameConfigStore>();
        services.AddSingleton<ILauncherSettingsStore>(new FakeLauncherSettingsStore(!options.Still));
    }

    // The channel and the folder are written down, so that a launcher.json which did not apply can be seen.
    private static void LogSettings(IServiceProvider provider, LauncherSettingsStore settings)
    {
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(AppServices));
        if (settings.LoadProblem is { } problem)
        {
            LogUnreadableSettings(logger, LauncherSettingsStore.FileName, problem);
        }

        // As text: the log would put quotes around any other value.
        var channel = settings.Channel.ToString();
        LogUsedSettings(logger, channel, settings.InstallRoot);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "{File} could not be read, the default settings apply: {Reason}")]
    private static partial void LogUnreadableSettings(ILogger logger, string file, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "Channel {Channel}, installation in {Folder}")]
    private static partial void LogUsedSettings(ILogger logger, string channel, string folder);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Demo options ignored: {Reason}")]
    private static partial void LogIgnoredOptions(ILogger logger, string reason);
}
