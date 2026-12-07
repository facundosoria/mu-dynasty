// <copyright file="ControlSocketScanner.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Gate;

/// <summary>
/// Finds the developer control socket in a program. The client reads its path from the environment
/// variable <c>MU_CONTROL_SOCKET</c>; that text is only compiled when <c>MU_ENABLE_CONTROL_SOCKET</c>
/// is defined (<c>MuMain/src/source/App/Control/ControlServer.h</c>).
/// </summary>
internal static class ControlSocketScanner
{
    /// <summary>The text which only a client with the control socket contains.</summary>
    public const string Marker = "MU_CONTROL_SOCKET";

    private static readonly byte[] Narrow = Encoding.ASCII.GetBytes(Marker);

    private static readonly byte[] Wide = Encoding.Unicode.GetBytes(Marker);

    /// <summary>Whether a program contains the control socket.</summary>
    /// <param name="content">The program.</param>
    /// <returns>Whether the marker appears, as bytes or as UTF-16LE.</returns>
    public static bool Contains(ReadOnlySpan<byte> content) => content.IndexOf(Narrow) >= 0 || content.IndexOf(Wide) >= 0;
}
