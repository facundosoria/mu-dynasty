// <copyright file="ProcessResult.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher;

/// <summary>How an external program ended.</summary>
/// <param name="ExitCode">Its exit code.</param>
/// <param name="Output">Its standard output followed by its error output.</param>
internal sealed record ProcessResult(int ExitCode, string Output);
