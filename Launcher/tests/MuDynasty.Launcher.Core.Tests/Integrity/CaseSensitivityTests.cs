// <copyright file="CaseSensitivityTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Integrity;

using MuDynasty.Launcher.Core.Integrity;

/// <summary>Checks which names differ only in case, without a file system.</summary>
[TestFixture]
public class CaseSensitivityTests
{
    /// <summary>Both of two entries of one folder are twins; entries of different folders are not.</summary>
    /// <param name="entries">The paths, separated by '|'.</param>
    /// <param name="twins">The paths with a twin, separated by '|'.</param>
    [TestCase("Main.exe|main.exe", "Main.exe|main.exe")]
    [TestCase("Main.exe|main.exe|MAIN.EXE|other.txt", "Main.exe|main.exe|MAIN.EXE")]
    [TestCase("Data/Item.bmd|Data/item.bmd", "Data/Item.bmd|Data/item.bmd")]
    [TestCase("Data|data|Data/Item.bmd|data/item.bmd", "Data|data")]
    [TestCase("a/x|b/X", "")]
    [TestCase("x|a/X|a/b/x", "")]
    [TestCase("Main.exe|Main.exe.bak|Main2.exe", "")]
    [TestCase("Main.exe", "")]
    [TestCase("a/S.ozj|a/\u017f.ozj", "")]
    [TestCase("a/s.ozj|a/\u017f.ozj|a/S.ozj", "a/s.ozj|a/S.ozj")]
    [TestCase("a/\u01c6|a/\u01c4", "a/\u01c6|a/\u01c4")]
    [TestCase("a/\u00e9.txt|a/b|a/\u00c9.TXT", "a/\u00e9.txt|a/\u00c9.TXT")]
    [TestCase("Main.exe|Main.exe", "")]
    public void TwinsAreFound(string entries, string twins)
        => Assert.That(
            CaseSensitivity.FindTwins(entries.Split('|')),
            Is.EquivalentTo(twins.Split('|', StringSplitOptions.RemoveEmptyEntries)));
}
