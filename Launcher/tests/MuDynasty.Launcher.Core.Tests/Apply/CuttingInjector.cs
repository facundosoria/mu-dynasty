// <copyright file="CuttingInjector.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Tests.Apply;

using MuDynasty.Launcher.Core.Apply;

/// <summary>Records the steps and cuts the power before one of them.</summary>
internal sealed class CuttingInjector : IApplyFaultInjector
{
    private readonly int _cutAt;

    /// <summary>Initializes a new instance of the <see cref="CuttingInjector"/> class.</summary>
    /// <param name="cutAt">The number of the step which fails, from 1; 0 for none.</param>
    public CuttingInjector(int cutAt = 0)
    {
        this._cutAt = cutAt;
    }

    /// <summary>Gets the steps so far, including the failed one.</summary>
    public List<(ApplyStep Step, string? Path)> Steps { get; } = [];

    /// <inheritdoc />
    public void BeforeStep(ApplyStep step, string? path)
    {
        this.Steps.Add((step, path));
        if (this.Steps.Count == this._cutAt)
        {
            throw new PowerCutException();
        }
    }
}
