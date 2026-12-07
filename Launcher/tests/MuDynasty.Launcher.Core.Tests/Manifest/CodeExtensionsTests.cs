// <copyright file="CodeExtensionsTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Manifest;

using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks which kinds the extensions of code allow.</summary>
[TestFixture]
public class CodeExtensionsTests
{
    private static readonly string[] Programs =
    [
        ".exe", ".dll", ".sys", ".asi", ".ocx", ".cpl", ".scr", ".com", ".pif",
        ".bat", ".cmd", ".ps1", ".psm1", ".msi", ".msp", ".msc", ".jar",
        ".lnk", ".url", ".scf", ".appref-ms", ".application", ".reg", ".inf", ".chm",
    ];

    private static readonly string[] Scripts = [".js", ".jse", ".vbs", ".vbe", ".wsf", ".wsh", ".hta"];

    /// <summary>A program must be executable.</summary>
    /// <param name="extension">The extension.</param>
    [TestCaseSource(nameof(Programs))]
    public void ProgramMustBeExecutable(string extension)
    {
        foreach (var path in new[] { "Data/extra" + extension, "Data/EXTRA" + extension.ToUpperInvariant() })
        {
            Assert.That(CodeExtensions.IsForbiddenAsData(path), Is.True, path);
            Assert.That(CodeExtensions.IsScriptAllowedAsCritical(path), Is.False, path);
            AssertKinds(path, FileKind.Executable);
        }
    }

    /// <summary>A script is critical or executable.</summary>
    /// <param name="extension">The extension.</param>
    [TestCaseSource(nameof(Scripts))]
    public void ScriptMayBeCriticalOrExecutable(string extension)
    {
        foreach (var path in new[] { "Data/UI/extra" + extension, "Data/UI/EXTRA" + extension.ToUpperInvariant() })
        {
            Assert.That(CodeExtensions.IsForbiddenAsData(path), Is.True, path);
            Assert.That(CodeExtensions.IsScriptAllowedAsCritical(path), Is.True, path);
            AssertKinds(path, FileKind.Critical, FileKind.Executable);
        }
    }

    /// <summary>Only the end of a path counts.</summary>
    /// <param name="path">The path.</param>
    [TestCase("Data/setup.exe.bmd")]
    [TestCase("Data/index.js.txt")]
    [TestCase("Data/UI/asset-manifest.json")]
    [TestCase("Data/js")]
    [TestCase("Data/Local/Text.bmd")]
    public void OtherFilesMayBeData(string path)
    {
        Assert.That(CodeExtensions.IsForbiddenAsData(path), Is.False);
        Assert.That(CodeExtensions.IsScriptAllowedAsCritical(path), Is.False);
        AssertKinds(path, FileKind.Data, FileKind.Critical, FileKind.Executable);
    }

    /// <summary>A missing path is refused.</summary>
    [Test]
    public void NullPathThrows()
    {
        Assert.That(() => CodeExtensions.IsForbiddenAsData(null!), Throws.ArgumentNullException);
        Assert.That(() => CodeExtensions.IsScriptAllowedAsCritical(null!), Throws.ArgumentNullException);
    }

    private static void AssertKinds(string path, params FileKind[] accepted)
    {
        foreach (var kind in Enum.GetValues<FileKind>())
        {
            var builder = new ManifestBuilder().AddFile(path, [1], kind);
            if (accepted.Contains(kind))
            {
                Assert.That(() => builder.BuildVerified(), Throws.Nothing, $"{path} as {kind}");
            }
            else
            {
                var exception = Assert.Throws<ManifestRejectedException>(() => builder.BuildVerified(), $"{path} as {kind}");
                Assert.That(exception!.Reason, Is.EqualTo(ManifestRejectionReason.InconsistentFile));
            }
        }
    }
}
