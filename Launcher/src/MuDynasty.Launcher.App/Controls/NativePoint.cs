// <copyright file="NativePoint.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Controls;

using System.Runtime.InteropServices;

/// <summary>A point in screen pixels.</summary>
/// <param name="X">The horizontal position.</param>
/// <param name="Y">The vertical position.</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct NativePoint(int X, int Y);
