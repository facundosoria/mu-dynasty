// <copyright file="UpdateScenario.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Apply;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.Core.Planning;
using MuDynasty.Launcher.Core.Scanning;
using MuDynasty.Launcher.Core.Tests.Transfer;
using MuDynasty.Launcher.Core.Transfer;
using MuDynasty.Launcher.TestKit;

/// <summary>
/// An installed version A and a downloaded version B which adds, changes and deletes files, turns a file into a
/// folder and a folder into a file, and stores one content in two places.
/// </summary>
internal sealed class UpdateScenario : IAsyncDisposable
{
    /// <summary>The files of version A.</summary>
    public static readonly IReadOnlyDictionary<string, string> VersionA = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Main.exe"] = "MZ version A",
        ["keep.txt"] = "unchanged",
        ["Data/change.bin"] = "change A",
        ["gone/deep/old.bin"] = "only in A",
        ["file-to-folder"] = "a file in A",
        ["folder-to-file/inner.txt"] = "inside a folder in A",
    };

    /// <summary>The files of version B.</summary>
    public static readonly IReadOnlyDictionary<string, string> VersionB = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Main.exe"] = "MZ version B",
        ["keep.txt"] = "unchanged",
        ["Data/change.bin"] = "change B",
        ["new/added.bin"] = "shared by two files",
        ["new/copy.bin"] = "shared by two files",
        ["file-to-folder/child.txt"] = "inside a folder in B",
        ["folder-to-file"] = "a file in B",
    };

    private UpdateScenario(EngineHarness engine, UpdatePlan plan, StagedSet staged)
    {
        this.Engine = engine;
        this.Plan = plan;
        this.Staged = staged;
    }

    /// <summary>Gets the engine.</summary>
    public EngineHarness Engine { get; }

    /// <summary>Gets the plan from A to B.</summary>
    public UpdatePlan Plan { get; }

    /// <summary>Gets the staged files of B.</summary>
    public StagedSet Staged { get; }

    /// <summary>Installs A and stages B.</summary>
    /// <returns>The scenario.</returns>
    public static async Task<UpdateScenario> CreateAsync()
    {
        var engine = await EngineHarness.StartAsync().ConfigureAwait(false);
        await engine.UpdateAsync(engine.Publish(Manifest(engine, VersionA, 20)), ScanMode.Full).ConfigureAwait(false);
        var plan = await engine.PlanAsync(engine.Publish(Manifest(engine, VersionB, 21))).ConfigureAwait(false);
        var staged = await engine.Downloader().DownloadAsync(plan, null, CancellationToken.None).ConfigureAwait(false);
        return new UpdateScenario(engine, plan, staged);
    }

    /// <summary>Describes a version.</summary>
    /// <param name="engine">The engine.</param>
    /// <param name="files">The files.</param>
    /// <param name="sequence">The sequence.</param>
    /// <returns>The builder.</returns>
    public static ManifestBuilder Manifest(EngineHarness engine, IReadOnlyDictionary<string, string> files, long sequence)
    {
        var builder = engine.NewManifest();
        builder.Sequence = sequence;
        foreach (var (path, content) in files)
        {
            var kind = path.EndsWith(".exe", StringComparison.Ordinal) ? FileKind.Executable : FileKind.Data;
            builder.AddFile(path, TestContent.Text(content), kind);
        }

        return builder;
    }

    /// <summary>Asserts that the game folder and the index are exactly one version.</summary>
    /// <param name="files">The expected files.</param>
    /// <param name="sequence">The expected sequence.</param>
    /// <returns>The task.</returns>
    public async Task AssertInstalledAsync(IReadOnlyDictionary<string, string> files, long sequence)
    {
        var game = this.Engine.Install.SnapshotGame().ToDictionary(file => file.Key, file => Encoding.UTF8.GetString(file.Value));
        Assert.That(game, Is.EquivalentTo(files));
        var index = await this.Engine.IndexStore.LoadAsync(CancellationToken.None).ConfigureAwait(false);
        Assert.That(index!.Sequence, Is.EqualTo(sequence));
        Assert.That(index.Files.Keys.Select(path => path.Value), Is.EquivalentTo(files.Keys));
        foreach (var (path, record) in index.Files)
        {
            var info = new FileInfo(this.Engine.Install.GamePath(path.Value));
            Assert.That((record.Size, record.LastWriteTimeUtc), Is.EqualTo((info.Length, info.LastWriteTimeUtc)), path.Value);
        }
    }

    /// <summary>Asserts that nothing of an apply is left over.</summary>
    public void AssertClean()
    {
        Assert.That(File.Exists(this.Engine.Layout.JournalPath), Is.False);
        Assert.That(Directory.EnumerateFileSystemEntries(this.Engine.Layout.BackupDirectory), Is.Empty);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => this.Engine.DisposeAsync();
}
