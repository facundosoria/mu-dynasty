// <copyright file="NativeRectangle.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.Runtime.InteropServices;

/// <summary>A rectangle in screen pixels.</summary>
/// <param name="Left">The left edge.</param>
/// <param name="Top">The top edge.</param>
/// <param name="Right">The right edge.</param>
/// <param name="Bottom">The bottom edge.</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct NativeRectangle(int Left, int Top, int Right, int Bottom);
