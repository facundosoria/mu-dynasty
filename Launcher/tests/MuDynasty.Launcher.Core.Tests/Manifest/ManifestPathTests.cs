// <copyright file="ManifestPathTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Manifest;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>Checks the path rules.</summary>
[TestFixture]
public class ManifestPathTests
{
    private const string Root = @"C:\Games\MU Dynasty\game";

    /// <summary>Valid paths are accepted and stay below the root.</summary>
    /// <param name="value">The path.</param>
    [TestCase("Main.exe")]
    [TestCase("Data/World1/a b.ozj")]
    [TestCase("fonts/x.ttf")]
    [TestCase(".hidden/..x/x..y")]
    [TestCase("console.txt")]
    [TestCase("COM10.dat")]
    [TestCase("~/x")]
    [TestCase("Data/~tmp.bmd")]
    [TestCase("Data/a~b1.bmd")]
    [TestCase("Data/1~.bmd")]
    [TestCase("Data/\u00f1and\u00fa/\U0001F600.bin")]
    public void ValidPathIsAccepted(string value)
    {
        Assert.That(ManifestPath.TryCreate(value, out var path, out var rejection), Is.True);
        Assert.That(rejection, Is.EqualTo(PathRejection.None));
        Assert.That(path.Value, Is.EqualTo(value));
        Assert.That(path.ToFullPath(Root), Does.StartWith(Root + @"\"));
    }

    /// <summary>The longest allowed path has 240 characters.</summary>
    [Test]
    public void LongestPathIsAccepted()
        => Assert.That(ManifestPath.TryCreate(new string('a', 240), out _, out _), Is.True);

    /// <summary>Invalid paths give their rejection.</summary>
    /// <param name="value">The path.</param>
    /// <param name="expected">The rejection.</param>
    [TestCase(null, PathRejection.Empty)]
    [TestCase("", PathRejection.Empty)]
    [TestCase("/x", PathRejection.Absolute)]
    [TestCase("C:/x", PathRejection.Absolute)]
    [TestCase("c:x", PathRejection.Absolute)]
    [TestCase(@"\\srv\x", PathRejection.Absolute)]
    [TestCase(@"a\b", PathRejection.Backslash)]
    [TestCase(@"\x", PathRejection.Backslash)]
    [TestCase("../x", PathRejection.DotSegment)]
    [TestCase("a/../b", PathRejection.DotSegment)]
    [TestCase("./a", PathRejection.DotSegment)]
    [TestCase("a//b", PathRejection.EmptySegment)]
    [TestCase("a/", PathRejection.EmptySegment)]
    [TestCase("Main.exe:ads", PathRejection.InvalidCharacter)]
    [TestCase("a<b", PathRejection.InvalidCharacter)]
    [TestCase("a|b", PathRejection.InvalidCharacter)]
    [TestCase("what?.txt", PathRejection.InvalidCharacter)]
    [TestCase("a\u0001b", PathRejection.InvalidCharacter)]
    [TestCase("a\nb", PathRejection.InvalidCharacter)]
    [TestCase("con", PathRejection.ReservedName)]
    [TestCase("Data/NUL.txt", PathRejection.ReservedName)]
    [TestCase("COM1.dat", PathRejection.ReservedName)]
    [TestCase("lpt9/x", PathRejection.ReservedName)]
    [TestCase("aux .txt", PathRejection.ReservedName)]
    [TestCase("conin$", PathRejection.ReservedName)]
    [TestCase("COM\u00b9", PathRejection.ReservedName)]
    [TestCase("a./b", PathRejection.TrailingDotOrSpace)]
    [TestCase("a /b", PathRejection.TrailingDotOrSpace)]
    [TestCase("x...", PathRejection.TrailingDotOrSpace)]
    [TestCase("MAIN~1.EXE", PathRejection.ShortNameAlias)]
    [TestCase("PROGRA~2/x.dll", PathRejection.ShortNameAlias)]
    [TestCase("Data/LOCALF~1/item.bmd", PathRejection.ShortNameAlias)]
    [TestCase("Data/item.b~3", PathRejection.ShortNameAlias)]
    [TestCase("~0", PathRejection.ShortNameAlias)]
    [TestCase("Data/exe\u202Egnp.bmd", PathRejection.InvalidCharacter)]
    [TestCase("a\u200Bb", PathRejection.InvalidCharacter)]
    [TestCase("a\u200Cb", PathRejection.InvalidCharacter)]
    [TestCase("a\u200Db", PathRejection.InvalidCharacter)]
    [TestCase("a\u200Eb", PathRejection.InvalidCharacter)]
    [TestCase("a\u2066b", PathRejection.InvalidCharacter)]
    [TestCase("\uFEFFMain.exe", PathRejection.InvalidCharacter)]
    [TestCase("soft\u00ADhyphen", PathRejection.InvalidCharacter)]
    [TestCase("tag\U000E0001", PathRejection.InvalidCharacter)]
    [TestCase("a\u00A0b", PathRejection.InvalidCharacter)]
    [TestCase("Main.exe\u00A0", PathRejection.InvalidCharacter)]
    [TestCase("a\u2007b", PathRejection.InvalidCharacter)]
    [TestCase("a\u202Fb", PathRejection.InvalidCharacter)]
    [TestCase("Data/a\u1680b.bmd", PathRejection.InvalidCharacter)]
    [TestCase("Data/a\u2000b.bmd", PathRejection.InvalidCharacter)]
    [TestCase("Data/a\u2003b.bmd", PathRejection.InvalidCharacter)]
    [TestCase("Data/a\u200Ab.bmd", PathRejection.InvalidCharacter)]
    [TestCase("Data/a\u205Fb.bmd", PathRejection.InvalidCharacter)]
    [TestCase("Data/a\u3000b.bmd", PathRejection.InvalidCharacter)]
    [TestCase("Data/a\u2028b.bmd", PathRejection.InvalidCharacter)]
    [TestCase("Data/a\u2029b.bmd", PathRejection.InvalidCharacter)]
    [TestCase("Data/a\u115Fb.bmd", PathRejection.InvalidCharacter)]
    [TestCase("Data/a\u1160b.bmd", PathRejection.InvalidCharacter)]
    [TestCase("Data/a\u3164b.bmd", PathRejection.InvalidCharacter)]
    [TestCase("Data/a\uFFA0b.bmd", PathRejection.InvalidCharacter)]
    [TestCase("Data/a\u034Fb.bmd", PathRejection.InvalidCharacter)]
    [TestCase("x.exe\u2003", PathRejection.InvalidCharacter)]
    public void InvalidPathIsRejected(string? value, PathRejection expected)
    {
        Assert.That(ManifestPath.TryCreate(value, out var path, out var rejection), Is.False);
        Assert.That(rejection, Is.EqualTo(expected));
        Assert.That(path, Is.EqualTo(default(ManifestPath)));
    }

    /// <summary>A path of 241 characters is too long.</summary>
    /// <param name="character">The repeated character.</param>
    [TestCase('a')]
    [TestCase('b')]
    public void TooLongPathIsRejected(char character)
    {
        Assert.That(ManifestPath.TryCreate(new string(character, 241), out _, out var rejection), Is.False);
        Assert.That(rejection, Is.EqualTo(PathRejection.TooLong));
    }

    /// <summary>An unpaired surrogate is no character.</summary>
    [Test]
    public void BrokenSurrogateIsRejected()
    {
        var value = "a" + (char)0xD800;

        Assert.That(ManifestPath.TryCreate(value, out _, out var rejection), Is.False);
        Assert.That(rejection, Is.EqualTo(PathRejection.InvalidCharacter));
    }

    /// <summary>The creating method throws for a rejected path.</summary>
    [Test]
    public void CreateThrowsForInvalidPath()
        => Assert.That(() => ManifestPath.Create("../x"), Throws.ArgumentException.With.Message.Contains(nameof(PathRejection.DotSegment)));

    /// <summary>The default value never names a file.</summary>
    [Test]
    public void DefaultPathHasNoFullPath()
        => Assert.That(() => default(ManifestPath).ToFullPath(Root), Throws.InvalidOperationException);

    /// <summary>A root which ends with a separator works the same.</summary>
    [Test]
    public void RootMayEndWithSeparator()
        => Assert.That(ManifestPath.Create("a/b").ToFullPath(@"C:\"), Is.EqualTo(@"C:\a\b"));

    /// <summary>Paths compare without case.</summary>
    [Test]
    public void PathsCompareWithoutCase()
    {
        var first = ManifestPath.Create("Data/Local/Item.bmd");
        var second = ManifestPath.Create("data/LOCAL/item.BMD");

        Assert.That(first, Is.EqualTo(second));
        Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
        Assert.That(first.ToString(), Is.EqualTo("Data/Local/Item.bmd"));
    }
}
