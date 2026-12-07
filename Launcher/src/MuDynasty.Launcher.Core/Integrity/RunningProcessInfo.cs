// <copyright file="RunningProcessInfo.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

/// <summary>A running process.</summary>
/// <param name="ProcessId">The process id.</param>
/// <param name="ImageName">The file name of the image.</param>
/// <param name="MainWindowTitle">The title of the main window, if any.</param>
public sealed record RunningProcessInfo(int ProcessId, string ImageName, string? MainWindowTitle);
