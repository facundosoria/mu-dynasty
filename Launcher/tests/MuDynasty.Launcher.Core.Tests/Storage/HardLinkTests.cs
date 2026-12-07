// <copyright file="HardLinkTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Storage;

using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Http;
using MuDynasty.Launcher.Core.Apply;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Planning;
using MuDynasty.Launcher.Core.Storage;
using MuDynasty.Launcher.Core.Tests.Apply;
using MuDynasty.Launcher.Core.Tests.Transfer;
using MuDynasty.Launcher.Core.Transfer;
using MuDynasty.Launcher.TestKit;

/// <summary>A hard link planted at a name of the launcher must never change the file elsewhere.</summary>
[TestFixture]
[Platform("Win")]
public class HardLinkTests
{
    private const string Victim = "a file elsewhere";

    private static readonly byte[] Content = TestContent.Random(100_000, 1);

    private EngineHarness _engine = null!;

    /// <summary>Starts the server.</summary>
    /// <returns>The task.</returns>
    [SetUp]
    public async Task SetUpAsync() => this._engine = await EngineHarness.StartAsync().ConfigureAwait(false);

    /// <summary>Stops the server.</summary>
    /// <returns>The task.</returns>
    [TearDown]
    public async Task TearDownAsync() => await this._engine.DisposeAsync().ConfigureAwait(false);

    /// <summary>A partial object which is a hard link is downloaded again from the start.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DoesNotAppendToALinkedPartialObjectAsync()
    {
        var plan = await this.PlanAsync(Content).ConfigureAwait(false);
        var outside = this.Plant(this.PartPath(plan));

        await this.DownloadAndCheckAsync(plan, Content).ConfigureAwait(false);

        AssertUntouched(outside);
        Assert.That(this._engine.Cdn.Requests.Single().Range, Is.EqualTo($"bytes=0-{Content.Length - 1}"));
    }

    /// <summary>The partial file of an empty object is created anew, not emptied.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DoesNotEmptyAFileThroughAnEmptyObjectAsync()
    {
        var builder = this._engine.NewManifest()
            .AddFile("Main.exe", Content, FileKind.Executable)
            .AddFile("empty", []);
        var plan = await this._engine.PlanAsync(this._engine.Publish(builder)).ConfigureAwait(false);
        var empty = plan.ToFetch.Single(file => file.Size == 0);
        var outside = this.Plant(Path.Combine(this._engine.Layout.ObjectsDirectory, empty.Object.PackedSha256 + ".part"));

        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);

        AssertUntouched(outside);
        Assert.That(new FileInfo(staged.FullPaths[empty.Path]).Length, Is.Zero);
    }

    /// <summary>The temporary file of the unpacking is created anew.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DoesNotOverwriteThroughALinkedTemporaryFileAsync()
    {
        var plan = await this.PlanAsync(Content).ConfigureAwait(false);
        var outside = this.Plant(this.StagedPath(plan) + ".tmp");

        await this.DownloadAndCheckAsync(plan, Content).ConfigureAwait(false);

        AssertUntouched(outside);
    }

    /// <summary>A partial pack which is a hard link is dropped, also when the server ignores ranges.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DoesNotWriteThroughALinkedPartialPackAsync()
    {
        var plan = await this.PlanAsync(Content).ConfigureAwait(false);
        var pack = plan.ToFetch[0].Object.Pack;
        var outside = this.Plant(Path.Combine(this._engine.Layout.PacksDirectory, pack + ".part"));
        this._engine.Cdn.Inject(Fault.IgnoreRange());

        await this.DownloadAndCheckAsync(plan, Content).ConfigureAwait(false);

        AssertUntouched(outside);
    }

    /// <summary>A staged file which is a hard link is not trusted, even with the right content.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DownloadsALinkedStagedFileAgainAsync()
    {
        var plan = await this.PlanAsync(Content).ConfigureAwait(false);
        var outside = this.Plant(this.StagedPath(plan), Content);

        await this.DownloadAndCheckAsync(plan, Content).ConfigureAwait(false);

        Assert.That(await File.ReadAllBytesAsync(outside).ConfigureAwait(false), Is.EqualTo(Content));
        Assert.That(this._engine.Cdn.Requests, Has.Count.EqualTo(1));
    }

    /// <summary>A file which is opened to be continued is replaced when it is a hard link.</summary>
    [Test]
    public void ReplacesALinkOpenedToContinue()
    {
        this._engine.Layout.EnsureCreated();
        var path = Path.Combine(this._engine.Layout.ObjectsDirectory, "late.part");
        var outside = this.Plant(path);

        using (var stream = CacheFile.OpenToContinue(this._engine.Layout.Root, path))
        {
            Assert.That(stream.Length, Is.Zero);
            stream.Write("new"u8);
        }

        AssertUntouched(outside);
        Assert.That(File.ReadAllText(path), Is.EqualTo("new"));
    }

    /// <summary>A file of its own is continued where it ends.</summary>
    [Test]
    public void ContinuesAFileOfItsOwn()
    {
        this._engine.Layout.EnsureCreated();
        var path = Path.Combine(this._engine.Layout.ObjectsDirectory, "own.part");
        File.WriteAllText(path, "old");

        using (var stream = CacheFile.OpenToContinue(this._engine.Layout.Root, path))
        {
            stream.Seek(0, SeekOrigin.End);
            stream.Write("new"u8);
        }

        Assert.That(File.ReadAllText(path), Is.EqualTo("oldnew"));
    }

    /// <summary>The temporary file of an atomic write is created anew.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DoesNotOverwriteThroughTheTemporaryFileOfTheStateAsync()
    {
        this._engine.Layout.EnsureCreated();
        var outside = this.Plant(this._engine.Layout.IndexPath + ".tmp");

        await AtomicFile.WriteAsync(
            this._engine.Layout.Root, this._engine.Layout.IndexPath, "index"u8.ToArray(), CancellationToken.None).ConfigureAwait(false);

        AssertUntouched(outside);
        Assert.That(await File.ReadAllTextAsync(this._engine.Layout.IndexPath).ConfigureAwait(false), Is.EqualTo("index"));
    }

    /// <summary>Deleting a read-only link, alone or in a folder, leaves the other name read-only.</summary>
    /// <param name="asTree">Whether the folder is deleted.</param>
    [TestCase(false)]
    [TestCase(true)]
    public void KeepsTheAttributesOfTheOtherName(bool asTree)
    {
        var root = this._engine.Layout.Root;
        var folder = Path.Combine(this._engine.Layout.ObjectsDirectory, "old");
        var path = Path.Combine(folder, "linked.part");
        var outside = this.Plant(path);
        File.SetAttributes(outside, FileAttributes.ReadOnly);
        try
        {
            if (asTree)
            {
                SafePath.DeleteTree(root, folder);
            }
            else
            {
                SafePath.DeleteFile(root, path);
            }

            Assert.That(File.Exists(path), Is.False);
            Assert.That(File.GetAttributes(outside).HasFlag(FileAttributes.ReadOnly), Is.True);
            AssertUntouched(outside);
        }
        finally
        {
            File.SetAttributes(outside, FileAttributes.Normal);
        }
    }

    /// <summary>A staged file which becomes a link before it moves never reaches the game folder.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DoesNotPlaceALinkedStagedFileAsync()
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        var engine = scenario.Engine;
        var file = scenario.Plan.ToFetch.Single(file => file.Path.Value == "Main.exe");
        var staged = scenario.Staged.FullPaths[file.Path];
        var content = await File.ReadAllBytesAsync(staged).ConfigureAwait(false);
        var outside = string.Empty;
        var planter = new PlantingInjector(ApplyStep.Place, "Main.exe", () =>
        {
            File.Delete(staged);
            outside = Plant(engine, staged, content);
        });

        Assert.ThrowsAsync<InvalidDataException>(
            () => engine.Applier(planter).ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).AsTask());
        await engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false);

        await scenario.AssertInstalledAsync(UpdateScenario.VersionA, 20).ConfigureAwait(false);
        Assert.That(File.Exists(staged), Is.False);
        Assert.That(await File.ReadAllBytesAsync(outside).ConfigureAwait(false), Is.EqualTo(content));

        // The next attempt downloads the content again and succeeds.
        await engine.UpdateAsync(scenario.Plan.Target).ConfigureAwait(false);
        await scenario.AssertInstalledAsync(UpdateScenario.VersionB, 21).ConfigureAwait(false);
    }

    /// <summary>A linked staged file is refused before the first file moves.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RefusesALinkedStagedFileBeforeTheJournalAsync()
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        var staged = scenario.Staged.FullPaths.First().Value;
        var content = await File.ReadAllBytesAsync(staged).ConfigureAwait(false);
        File.Delete(staged);
        Plant(scenario.Engine, staged, content);

        Assert.ThrowsAsync<InvalidDataException>(
            () => scenario.Engine.Applier().ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).AsTask());

        await scenario.AssertInstalledAsync(UpdateScenario.VersionA, 20).ConfigureAwait(false);
        scenario.AssertClean();
    }

    /// <summary>A game file which is a link is removed instead of being kept as a backup.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DoesNotBackUpALinkedGameFileAsync()
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        var engine = scenario.Engine;
        var target = engine.Install.GamePath("Main.exe");
        File.Delete(target);
        var outside = Plant(engine, target);
        var cut = new PlantingInjector(ApplyStep.Commit, null, () => throw new PowerCutException());

        Assert.ThrowsAsync<PowerCutException>(
            () => engine.Applier(cut).ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).AsTask());
        var backups = Directory.EnumerateFiles(engine.Layout.BackupDirectory, "Main.exe", SearchOption.AllDirectories);
        Assert.That(backups, Is.Empty);
        await engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false);

        // The rolled back path stays empty, so the next scan fetches the file.
        Assert.That(File.Exists(target), Is.False);
        AssertUntouched(outside);
        scenario.AssertClean();
    }

    /// <summary>A backup which became a link is not restored.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DoesNotRestoreALinkedBackupAsync()
    {
        await using var scenario = await UpdateScenario.CreateAsync().ConfigureAwait(false);
        var engine = scenario.Engine;
        var cut = new PlantingInjector(ApplyStep.Commit, null, () => throw new PowerCutException());
        Assert.ThrowsAsync<PowerCutException>(
            () => engine.Applier(cut).ApplyAsync(scenario.Plan, scenario.Staged, null, CancellationToken.None).AsTask());
        var saved = Directory.EnumerateFiles(engine.Layout.BackupDirectory, "Main.exe", SearchOption.AllDirectories).Single();
        File.Delete(saved);
        var outside = Plant(engine, saved);

        await engine.Applier().RecoverAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.That(File.Exists(engine.Install.GamePath("Main.exe")), Is.False);
        AssertUntouched(outside);
        scenario.AssertClean();
    }

    private static string Plant(EngineHarness engine, string path, byte[]? content = null)
    {
        var outside = Path.Combine(engine.Install.Root, $"victim-{Guid.NewGuid():N}");
        File.WriteAllBytes(outside, content ?? TestContent.Text(Victim));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (!CreateHardLink(path, outside, 0))
        {
            Assert.Ignore("This file system has no hard links.");
        }

        return outside;
    }

    private static void AssertUntouched(string outside) => Assert.That(File.ReadAllText(outside), Is.EqualTo(Victim));

    [DllImport("kernel32.dll", EntryPoint = "CreateHardLinkW", CharSet = CharSet.Unicode, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateHardLink(string link, string existing, nint securityAttributes);

    private string Plant(string path, byte[]? content = null) => Plant(this._engine, path, content);

    private string PartPath(UpdatePlan plan)
        => Path.Combine(this._engine.Layout.ObjectsDirectory, plan.ToFetch[0].Object.PackedSha256 + ".part");

    private string StagedPath(UpdatePlan plan)
        => Path.Combine(this._engine.Layout.StagedDirectory, plan.ToFetch[0].Sha256.ToString());

    private async Task<UpdatePlan> PlanAsync(byte[] content)
    {
        var builder = this._engine.NewManifest().AddFile("Main.exe", content, FileKind.Executable);
        return await this._engine.PlanAsync(this._engine.Publish(builder)).ConfigureAwait(false);
    }

    private async Task DownloadAndCheckAsync(UpdatePlan plan, byte[] content)
    {
        var staged = await this._engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);
        Assert.That(await File.ReadAllBytesAsync(staged.FullPaths.Values.Single()).ConfigureAwait(false), Is.EqualTo(content));
    }

    private sealed class PlantingInjector(ApplyStep at, string? wanted, Action plant) : IApplyFaultInjector
    {
        public void BeforeStep(ApplyStep step, string? path)
        {
            if (step == at && path == wanted)
            {
                plant();
            }
        }
    }
}
