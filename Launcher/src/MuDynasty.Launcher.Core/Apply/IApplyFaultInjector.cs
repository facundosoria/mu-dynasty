// <copyright file="IApplyFaultInjector.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Apply;

/// <summary>Lets a test stop an apply or a recovery at any step, like a power cut.</summary>
internal interface IApplyFaultInjector
{
    /// <summary>Called before each step; throwing stops the work there.</summary>
    /// <param name="step">The next step.</param>
    /// <param name="path">The manifest path of the step, if it concerns one file.</param>
    void BeforeStep(ApplyStep step, string? path);
}
