// <copyright file="ProcessInspectorTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Integrity;

using System.Diagnostics;
using MuDynasty.Launcher.Core.Integrity;
using MuDynasty.Launcher.Core.Manifest;
using MuDynasty.Launcher.TestKit;

/// <summary>Checks the process blocklist.</summary>
[TestFixture]
public class ProcessInspectorTests
{
    private static readonly ProcessRule[] Rules =
    [
        new("cheatengine-x86_64.exe", null),
        new(null, "Cheat Engine"),
    ];

    /// <summary>An image matches exactly, a title when it contains the text; neither cares about case.</summary>
    /// <param name="image">The image of the process.</param>
    /// <param name="title">The title of the process.</param>
    /// <param name="blocked">Whether it is blocked.</param>
    [TestCase("cheatengine-x86_64.exe", null, true)]
    [TestCase("CheatEngine-X86_64.EXE", null, true)]
    [TestCase("cheatengine-x86_64.exe.bak", null, false)]
    [TestCase("my-cheatengine-x86_64.exe", null, false)]
    [TestCase("other.exe", "Cheat Engine", true)]
    [TestCase("other.exe", "The CHEAT ENGINE 7.5", true)]
    [TestCase("other.exe", "Cheat-Engine", false)]
    [TestCase("other.exe", null, false)]
    [TestCase("Cheat Engine", "notes", false)]
    public void RulesMatchImagesAndTitles(string image, string? title, bool blocked)
    {
        var inspector = new ProcessInspector(new FakeProcessSnapshot().Add(image, title));

        Assert.That(inspector.FindBlocked(Rules), Has.Count.EqualTo(blocked ? 1 : 0));
    }

    /// <summary>Each blocked process is reported once, with the first rule which it matches.</summary>
    [Test]
    public void ProcessIsReportedOnce()
    {
        var snapshot = new FakeProcessSnapshot()
            .Add("cheatengine-x86_64.exe", "Cheat Engine")
            .Add("explorer.exe")
            .Add("renamed.exe", "Cheat Engine");

        var blocked = new ProcessInspector(snapshot).FindBlocked(Rules);

        Assert.That(blocked, Is.EqualTo(new[]
        {
            new BlockedProcess(snapshot.Processes[0], Rules[0]),
            new BlockedProcess(snapshot.Processes[2], Rules[1]),
        }));
    }

    /// <summary>Without rules, or with empty ones, nothing is blocked.</summary>
    [Test]
    public void EmptyRulesBlockNothing()
    {
        var inspector = new ProcessInspector(new FakeProcessSnapshot().Add("game.exe", "title"));

        Assert.That(inspector.FindBlocked([]), Is.Empty);
        Assert.That(inspector.FindBlocked([new ProcessRule(string.Empty, null), new ProcessRule(null, string.Empty)]), Is.Empty);
    }

    /// <summary>A process which ends while the list is read is left out.</summary>
    [Test]
    public void ProcessWhichEndedIsSkipped()
    {
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/c exit")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
        };
        using var process = Process.Start(start)!;
        process.WaitForExit();

        Assert.That(SystemProcessSnapshotProvider.Describe(process), Is.Null);
    }

    /// <summary>The real list contains this process with its image name.</summary>
    [Test]
    public void SystemSnapshotListsThisProcess()
    {
        using var current = Process.GetCurrentProcess();

        var processes = new SystemProcessSnapshotProvider().Capture();

        var self = processes.Single(process => process.ProcessId == current.Id);
        Assert.That(self.ImageName, Is.EqualTo(Path.GetFileName(Environment.ProcessPath)).IgnoreCase);
        Assert.That(processes.Select(process => process.ImageName), Has.All.EndsWith(".exe"));
    }
}
