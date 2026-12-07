// <copyright file="MotionTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Themes;

using MuDynasty.Launcher.App.Controls;

/// <summary>The curves of the animations and the rule which turns them off or pauses them.</summary>
[TestFixture]
public class MotionTests
{
    /// <summary>The animations run only when allowed and visible.</summary>
    /// <param name="system">Windows allows animations.</param>
    /// <param name="player">The player allows animations.</param>
    /// <param name="minimized">The window is minimized.</param>
    /// <param name="covered">The window is covered.</param>
    /// <param name="expected">The mode.</param>
    [TestCase(true, true, false, false, MotionMode.Running)]
    [TestCase(true, true, true, false, MotionMode.Paused)]
    [TestCase(true, true, false, true, MotionMode.Paused)]
    [TestCase(false, true, false, false, MotionMode.Still)]
    [TestCase(true, false, false, false, MotionMode.Still)]
    [TestCase(false, true, true, true, MotionMode.Still)]
    public void TheModeFollowsSettingsAndVisibility(bool system, bool player, bool minimized, bool covered, MotionMode expected)
        => Assert.That(MotionPolicy.Decide(system, player, minimized, covered), Is.EqualTo(expected));

    /// <summary>The curves start at zero, end at one and keep their shape.</summary>
    [Test]
    public void CurvesStartAndEndWhereTheyShould()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Easing.OutSoft(0), Is.Zero);
            Assert.That(Easing.OutSoft(1), Is.EqualTo(1));
            Assert.That(Easing.OutSoft(0.5), Is.GreaterThan(0.8));
            Assert.That(Easing.InOut(0.5), Is.EqualTo(0.5).Within(0.001));
            Assert.That(Easing.Alternate(0, 5), Is.Zero);
            Assert.That(Easing.Alternate(5, 5), Is.EqualTo(1).Within(0.001));
            Assert.That(Easing.Alternate(10, 5), Is.Zero.Within(0.001));
            Assert.That(Easing.Progress(1.5, 1, 1), Is.EqualTo(0.5));
        });
    }

    /// <summary>Key frames are joined by straight lines.</summary>
    /// <param name="progress">The progress.</param>
    /// <param name="expected">The value.</param>
    [TestCase(0, 0)]
    [TestCase(0.08, 1)]
    [TestCase(0.14, 0.575)]
    [TestCase(1, 0)]
    [TestCase(2, 0)]
    public void KeyFramesInterpolate(double progress, double expected)
        => Assert.That(
            Easing.KeyFrames(progress, [(0, 0), (0.08, 1), (0.2, 0.15), (0.34, 0.85), (1, 0)]),
            Is.EqualTo(expected).Within(0.0001));
}
