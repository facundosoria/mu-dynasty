// <copyright file="ListedFileMatchesTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Integrity;

using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks which of the files with a listed name count as the listed file, without a file system.</summary>
[TestFixture]
public class ListedFileMatchesTests
{
    private static readonly ClientManifest Manifest = new ManifestBuilder().BuildVerified().Manifest;

    /// <summary>A single match counts in any case; of several only the exact spelling does.</summary>
    /// <param name="onDisk">The files on disk, separated by '|'.</param>
    /// <param name="impostors">The files which do not count, separated by '|'.</param>
    [TestCase("Main.exe", "")]
    [TestCase("MAIN.EXE", "")]
    [TestCase("data/local/item.bmd", "")]
    [TestCase("Main.exe|main.exe", "main.exe")]
    [TestCase("main.exe|Main.exe", "main.exe")]
    [TestCase("main.exe|MAIN.EXE", "main.exe|MAIN.EXE")]
    [TestCase("Main.exe|main.exe|MAIN.EXE", "main.exe|MAIN.EXE")]
    [TestCase("Data/Local/Item.bmd|data/Local/Item.bmd", "data/Local/Item.bmd")]
    [TestCase("Data/Local/item.bmd|Data/Local/Item.bmd", "Data/Local/item.bmd")]
    [TestCase("main.exe|data/local/item.bmd", "")]
    public void OnlyOneSpellingCounts(string onDisk, string impostors)
    {
        var matches = new ListedFileMatches(Manifest);
        foreach (var path in onDisk.Split('|'))
        {
            Assert.That(matches.TryAdd(path), Is.True, path);
        }

        Assert.That(
            matches.Impostors(),
            Is.EquivalentTo(impostors.Split('|', StringSplitOptions.RemoveEmptyEntries)));
    }

    /// <summary>A name which the manifest does not list is not collected.</summary>
    /// <param name="path">The file on disk.</param>
    [TestCase("main.exe.bak")]
    [TestCase("Main.exe.")]
    [TestCase("Data/Item.bmd")]
    public void UnlistedNameIsNotAdded(string path)
    {
        var matches = new ListedFileMatches(Manifest);

        Assert.That(matches.TryAdd(path), Is.False);
        Assert.That(matches.Impostors(), Is.Empty);
    }
}
