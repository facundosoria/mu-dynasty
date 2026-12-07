// <copyright file="PathGlobTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Manifest;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>Checks the glob matching.</summary>
[TestFixture]
public class PathGlobTests
{
    /// <summary>The table of patterns and paths.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="path">The path.</param>
    /// <param name="expected">Whether it matches.</param>
    [TestCase("*.log", "MuError.log", true)]
    [TestCase("*.log", "MUERROR.LOG", true)]
    [TestCase("*.log", "logs/a.log", false)]
    [TestCase("**/*.dll", "version.dll", true)]
    [TestCase("**/*.dll", "a/b/c/Version.DLL", true)]
    [TestCase("**/*.dll", @"a\b\version.dll", true)]
    [TestCase("**/*.dll", "version.dll.txt", false)]
    [TestCase("Data/**", "Data/World1/x.ozj", true)]
    [TestCase("Data/**", "data/x", true)]
    [TestCase("Data/**", "Data", true)]
    [TestCase("Data/**", "Database/x", false)]
    [TestCase("Data/*", "Data/a/b", false)]
    [TestCase("a/**/b", "a/b", true)]
    [TestCase("a/**/b", "a/x/y/b", true)]
    [TestCase("a/**/b", "a/x/y/c", false)]
    [TestCase("a/**/**/b", "a/b", true)]
    [TestCase("**", "any/thing", true)]
    [TestCase("file?.txt", "file1.txt", true)]
    [TestCase("file?.txt", "file.txt", false)]
    [TestCase("file?.txt", "file10.txt", false)]
    [TestCase("a?b", "a/b", false)]
    [TestCase("*a*b*", "xxaxxbxx", true)]
    [TestCase("*a*b*", "xxbxxaxx", false)]
    [TestCase("Main.exe", "main.EXE", true)]
    [TestCase("Main.exe", "sub/Main.exe", false)]
    [TestCase("MuError.log", "MuError.log.exe", false)]
    public void PatternMatches(string pattern, string path, bool expected)
        => Assert.That(PathGlob.Parse(pattern).IsMatch(path), Is.EqualTo(expected));

    /// <summary>Invalid patterns are refused.</summary>
    /// <param name="pattern">The pattern.</param>
    [TestCase("")]
    [TestCase("/x")]
    [TestCase(@"a\b")]
    [TestCase("***")]
    [TestCase("a**")]
    [TestCase("a//b")]
    [TestCase("a/")]
    public void InvalidPatternThrows(string pattern)
        => Assert.That(() => PathGlob.Parse(pattern), Throws.TypeOf<FormatException>());

    /// <summary>The pattern is kept as written.</summary>
    [Test]
    public void PatternIsKept()
    {
        var glob = PathGlob.Parse("Data/**");

        Assert.That(glob.Pattern, Is.EqualTo("Data/**"));
        Assert.That(glob.ToString(), Is.EqualTo("Data/**"));
    }
}
