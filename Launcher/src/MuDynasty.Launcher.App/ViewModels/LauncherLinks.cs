// <copyright file="LauncherLinks.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.ViewModels;

/// <summary>The pages which the footer opens in the browser.</summary>
/// <param name="Web">The web page, if configured.</param>
/// <param name="Discord">The Discord invitation, if configured.</param>
public sealed record LauncherLinks(Uri? Web, Uri? Discord);
