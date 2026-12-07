// <copyright file="SelfUpdateCompositionTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Updates;

using System.IO;
using Microsoft.Extensions.DependencyInjection;
using MuDynasty.Launcher.App.Composition;
using MuDynasty.Launcher.App.DesignTime;
using MuDynasty.Launcher.App.Tests.Composition;
using MuDynasty.Launcher.App.Updates;
using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.SelfUpdate;
using MuDynasty.Launcher.Core.Sources;
using MuDynasty.Launcher.Core.Workflow;
using Velopack.Sources;

/// <summary>How the self update is connected, and the feed of developers.</summary>
[TestFixture]
public class SelfUpdateCompositionTests
{
    /// <summary>The window talks to the engine through the self update.</summary>
    [Test]
    public void TheEngineIsWrappedByTheSelfUpdate()
    {
        using var folder = new TempFolder();
        using var services = Build([], debugBuild: false, folder);

        Assert.Multiple(() =>
        {
            Assert.That(services.GetRequiredService<ILauncherWorkflow>(), Is.InstanceOf<SelfUpdatingWorkflow>());
            Assert.That(services.GetRequiredService<ILauncherSelfUpdater>(), Is.InstanceOf<VelopackLauncherUpdater>());
            Assert.That(services.GetRequiredService<ILauncherUpdateGate>(), Is.InstanceOf<LauncherUpdateGate>());
            Assert.That(
                services.GetRequiredService<IManifestProvider>(),
                Is.SameAs(services.GetRequiredService<RememberingManifestProvider>()));
        });
    }

    /// <summary>The self update needs the engine.</summary>
    [Test]
    public void TheSelfUpdateCannotComeBeforeTheEngine()
        => Assert.That(
            () => new ServiceCollection().AddLauncherSelfUpdate([], debugBuild: false),
            Throws.InvalidOperationException);

    /// <summary>A Release build refuses a developer feed like a developer server: it reports it and leaves.</summary>
    /// <param name="args">The command line.</param>
    [TestCase("--dev-feed", @"C:\feed")]
    [TestCase("--dev-feed")]
    [TestCase("--demo", "--dev-feed", @"C:\feed")]
    public void ADeveloperFeedIsRefusedInRelease(params string[] args)
    {
        using var folder = new TempFolder();

        using var services = Build(args, debugBuild: false, folder);

        Assert.Multiple(() =>
        {
            Assert.That(services.GetRequiredService<DemoOptions>().Error, Does.Contain("--dev-feed").And.Contain("Debug"));
            Assert.That(services.GetService<LauncherCoreOptions>(), Is.Null);
            Assert.That(services.GetService<IUpdateEngineFactory>(), Is.Null);
        });
    }

    /// <summary>A Debug build takes the packages from the folder of a developer.</summary>
    [Test]
    public void ADeveloperFeedIsUsedInDebug()
    {
        using var folder = new TempFolder();

        using var services = Build(["--dev-feed", folder.Path], debugBuild: true, folder);
        var factory = (VelopackUpdateEngineFactory)services.GetRequiredService<IUpdateEngineFactory>();
        var source = factory.SourceOf(new Uri("https://github.com/mu-dynasty/launcher/"));

        Assert.That(source, Is.InstanceOf<SimpleFileSource>());
        Assert.That(((SimpleFileSource)source).BaseDirectory.FullName, Is.EqualTo(Path.GetFullPath(folder.Path)));
    }

    /// <summary>The option needs a folder.</summary>
    /// <param name="args">The command line.</param>
    [TestCase("--dev-feed")]
    [TestCase("--dev-feed", " ")]
    [TestCase("--dev-feed", "--dev-server")]
    public void ADeveloperFeedWithoutFolderIsRefused(params string[] args)
        => Assert.That(() => DeveloperFeed.Parse(args, debugBuild: true), Throws.ArgumentException);

    /// <summary>Repositories of GitHub are read through its releases, other addresses as folders.</summary>
    /// <param name="feed">The feed of the manifest.</param>
    /// <param name="source">The expected kind of source.</param>
    [TestCase("https://github.com/mu-dynasty/launcher/", typeof(GithubSource))]
    [TestCase("https://GitHub.com/mu-dynasty/launcher/", typeof(GithubSource))]
    [TestCase("https://cdn.example.invalid/launcher/", typeof(SimpleWebSource))]
    [TestCase("https://github.com.example.invalid/launcher/", typeof(SimpleWebSource))]
    public void TheFeedDecidesTheSource(string feed, Type source)
        => Assert.That(new VelopackUpdateEngineFactory(null).SourceOf(new Uri(feed)), Is.InstanceOf(source));

    /// <summary>The repository is written without the final slash of the manifest.</summary>
    [Test]
    public void TheRepositoryOfGitHubHasNoFinalSlash()
    {
        var source = (GithubSource)new VelopackUpdateEngineFactory(null).SourceOf(new Uri("https://github.com/mu-dynasty/launcher/"));

        Assert.That(source.RepoUri, Is.EqualTo(new Uri("https://github.com/mu-dynasty/launcher")));
    }

    private static ServiceProvider Build(string[] args, bool debugBuild, TempFolder folder)
        => (ServiceProvider)AppServices.Build(args, TestEnvironments.Configured(debugBuild, folder.Path));
}
