// <copyright file="ExtraFileFinding.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Integrity;

/// <summary>An extra file of the game folder.</summary>
/// <param name="RelativePath">The path relative to the game folder.</param>
/// <param name="Action">What happens with it.</param>
/// <param name="Reason">Why.</param>
public sealed record ExtraFileFinding(string RelativePath, ExtraFileAction Action, ExtraFileReason Reason);
