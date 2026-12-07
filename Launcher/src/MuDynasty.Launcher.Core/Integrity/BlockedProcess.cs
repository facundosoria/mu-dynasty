// <copyright file="BlockedProcess.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>A running process which a rule blocks.</summary>
/// <param name="Process">The process.</param>
/// <param name="Rule">The rule.</param>
public sealed record BlockedProcess(RunningProcessInfo Process, ProcessRule Rule);
