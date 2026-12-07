// <copyright file="FakeProcessRunner.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Tests.Support;

/// <summary>Answers <c>git tag</c> from a list and records every program which would run.</summary>
internal sealed class FakeProcessRunner : IProcessRunner
{
    private readonly List<(string File, IReadOnlyList<string> Arguments, string Folder)> _calls = [];

    /// <summary>Gets the tags of the commit.</summary>
    public IList<string> Tags { get; } = [];

    /// <summary>Gets or sets the exit code of the programs other than git.</summary>
    public int ExitCode { get; set; }

    /// <summary>Gets the programs which ran.</summary>
    public IReadOnlyList<(string File, IReadOnlyList<string> Arguments, string Folder)> Calls => this._calls;

    /// <inheritdoc />
    public Task<ProcessResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        string workingDirectory,
        CancellationToken cancellationToken)
    {
        this._calls.Add((fileName, arguments, workingDirectory));
        return Task.FromResult(fileName == "git"
            ? new ProcessResult(0, string.Join("\n", this.Tags))
            : new ProcessResult(this.ExitCode, "done"));
    }
}
