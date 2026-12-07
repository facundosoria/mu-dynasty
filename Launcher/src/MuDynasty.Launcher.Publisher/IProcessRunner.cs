// <copyright file="IProcessRunner.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher;

/// <summary>Runs the external tools of a publication (git and wrangler).</summary>
internal interface IProcessRunner
{
    /// <summary>Runs a program and waits for it.</summary>
    /// <param name="fileName">The program.</param>
    /// <param name="arguments">Its arguments, one per item.</param>
    /// <param name="workingDirectory">The folder it runs in.</param>
    /// <param name="cancellationToken">Cancels the wait and ends the program.</param>
    /// <returns>The exit code and the output.</returns>
    Task<ProcessResult> RunAsync(string fileName, IReadOnlyList<string> arguments, string workingDirectory, CancellationToken cancellationToken);
}
