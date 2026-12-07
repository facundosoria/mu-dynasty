// <copyright file="PanelGateTests.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.ViewModels;

using System.Diagnostics.CodeAnalysis;
using MuDynasty.Launcher.App.ViewModels;

/// <summary>Only one panel opens at a time.</summary>
[TestFixture]
public class PanelGateTests
{
    /// <summary>A second request while the first panel still loads is ignored.</summary>
    /// <returns>The task.</returns>
    [Test]
    [SuppressMessage("Usage", "VSTHRD003", Justification = "The test completes the loading task itself.")]
    public async Task ASecondPanelDoesNotOpenWhileTheFirstLoadsAsync()
    {
        var gate = new PanelGate();
        var loading = new TaskCompletionSource();
        var second = 0;
        var first = gate.TryRunAsync(() => loading.Task);

        var ran = await gate.TryRunAsync(() =>
        {
            second++;
            return Task.CompletedTask;
        }).ConfigureAwait(true);

        Assert.That(ran, Is.False);
        Assert.That(second, Is.Zero);
        loading.SetResult();
        Assert.That(await first.ConfigureAwait(true), Is.True);
        Assert.That(await gate.TryRunAsync(() => Task.CompletedTask).ConfigureAwait(true), Is.True);
    }

    /// <summary>A failed opening does not block the next one.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AFailureReleasesTheGateAsync()
    {
        var gate = new PanelGate();

        Assert.That(
            async () => await gate.TryRunAsync(() => Task.FromException(new InvalidOperationException())).ConfigureAwait(true),
            Throws.InvalidOperationException);
        Assert.That(await gate.TryRunAsync(() => Task.CompletedTask).ConfigureAwait(true), Is.True);
    }
}
