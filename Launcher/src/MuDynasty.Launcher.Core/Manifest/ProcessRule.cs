// <copyright file="ProcessRule.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

/// <summary>One rule of the process blocklist; exactly one of the two values is set.</summary>
/// <param name="Image">The file name of the process image.</param>
/// <param name="WindowTitle">A text which the main window title contains.</param>
public sealed record ProcessRule(string? Image, string? WindowTitle);
