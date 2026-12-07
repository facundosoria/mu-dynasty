// <copyright file="LauncherMessage.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Workflow;

/// <summary>A message which the window translates.</summary>
/// <param name="Code">The code.</param>
/// <param name="Argument">A value which the text may show.</param>
/// <param name="LogDetail">A detail in English, for the logs and the details window.</param>
public sealed record LauncherMessage(LauncherErrorCode Code, string? Argument, string? LogDetail);
